using ClosedXML.Excel;
using InventorySystem.Domain.Entities;
using InventorySystem.Application.Common.Excel;
using InventorySystem.Application.Common.Excel.Validation;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Application.Common.Localization;
using InventorySystem.Application.Features.InventorySessions.Commands.ConfirmInventoryImport;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Import.Confirm;

public class InventoryImportConfirmService
{
    private readonly IApplicationDbContext _context;
    private readonly IMediator _mediator;
    private readonly IAuditLogService _auditLogService;
    private readonly IInventoryLinkWriter _links;

    public InventoryImportConfirmService(
        IApplicationDbContext context,
        IMediator mediator,
        IAuditLogService auditLogService,
        IInventoryLinkWriter links)
    {
        _context = context;
        _mediator = mediator;
        _auditLogService = auditLogService;
        _links = links;
    }

    public async Task<InventoryImportConfirmResponse> ConfirmAsync(
        InventoryImportConfirmRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateFile(
            request.BeforeFileStream,
            request.BeforeFileName);

        ValidateFile(
            request.AfterFileStream,
            request.AfterFileName);

        var beforeRows = ReadExcel(request.BeforeFileStream, LocalizationKeys.Excel.BeforeFile);
        var afterRows = ReadExcel(request.AfterFileStream, LocalizationKeys.Excel.AfterFile);

        var beforeHeaderRow =
            DetectHeader(request.BeforeFileStream);

        var afterHeaderRow =
            DetectHeader(request.AfterFileStream);

        // ValidateExcelRows(
        //     beforeRows,
        //     beforeHeaderRow);

        // ValidateExcelRows(
        //     afterRows,
        //     afterHeaderRow);
        var beforeValidation = ExcelValidator.Validate(
    beforeRows,
    beforeHeaderRow);

        if (!beforeValidation.IsValid)
        {
            var error = beforeValidation.Errors.First();

            throw new InvalidOperationException(
                $"Before Excel: Row {error.RowNumber}, ItemCode '{error.ItemCode}', {error.MessageKey}");
        }

        var afterValidation = ExcelValidator.Validate(
            afterRows,
            afterHeaderRow);

        if (!afterValidation.IsValid)
        {
            var error = afterValidation.Errors.First();

            throw new InvalidOperationException(
                $"After Excel: Row {error.RowNumber}, ItemCode '{error.ItemCode}', {error.MessageKey}");
        }

        var branch = await _context.Branches.FirstOrDefaultAsync(x => x.Id == request.BranchId, cancellationToken);
        if (branch == null)
            throw new InvalidOperationException(LocalizationKeys.Branch.NotFound);

        var store = await _context.Stores.FirstOrDefaultAsync(x => x.Id == request.StoreId, cancellationToken);
        if (store == null)
            throw new InvalidOperationException(LocalizationKeys.Store.NotFound);

        if (!string.Equals(store.BranchCode?.Trim(), branch.BranchCode?.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(LocalizationKeys.Store.NotBelongToBranch);

        ValidateSelectedLocation(beforeRows, branch, store, LocalizationKeys.Excel.BeforeFile);
        ValidateSelectedLocation(afterRows, branch, store, LocalizationKeys.Excel.AfterFile);

        var sessionNumber =
            await GenerateSessionNumberAsync(
                cancellationToken);

        var sessionId = await _mediator.Send(
            new ConfirmInventoryImportCommand(
                beforeRows,
                afterRows,
                branch.Id,
                store.Id,
                DateTime.UtcNow,
                sessionNumber,
                request.InventoryType,
                request.BeforeFileName ?? string.Empty,
                request.AfterFileName ?? string.Empty) { AllowEmptyFiles = true },
            cancellationToken);

        var totalItems = beforeRows
            .Select(x => x.ItemCode?.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Union(
                afterRows
                    .Select(x => x.ItemCode?.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase)
            .Count();

        return new InventoryImportConfirmResponse
        {
            IsSuccess = true,
            InventorySessionId = sessionId,
            SessionNumber = sessionNumber,
            TotalItems = totalItems,
            Message = LocalizationKeys.Inventory.ImportSuccess
        };
    }

    // Replaces one session's comparison snapshot without changing shared item or price records.
    // New item codes are rejected until a separate, audited item-creation workflow is implemented.
    public async Task<bool> ReplaceAsync(int sessionId, InventoryImportConfirmRequest request, CancellationToken cancellationToken = default){
        if (sessionId <= 0) return false;
        ValidateFile(request.BeforeFileStream, request.BeforeFileName);
        ValidateFile(request.AfterFileStream, request.AfterFileName);
        var beforeRows = ReadExcel(request.BeforeFileStream, LocalizationKeys.Excel.BeforeFile);
        var afterRows = ReadExcel(request.AfterFileStream, LocalizationKeys.Excel.AfterFile);
        var beforeValidation = ExcelValidator.Validate(beforeRows, DetectHeader(request.BeforeFileStream));
        if (!beforeValidation.IsValid) throw new InvalidOperationException(LocalizationKeys.Excel.InvalidFile);
        var afterValidation = ExcelValidator.Validate(afterRows, DetectHeader(request.AfterFileStream));
        if (!afterValidation.IsValid) throw new InvalidOperationException(LocalizationKeys.Excel.InvalidFile);
        static Dictionary<string, InventoryExcelRow> Index(List<InventoryExcelRow> rows){
            var result = new Dictionary<string, InventoryExcelRow>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows){
                var code = row.ItemCode?.Trim();
                if (string.IsNullOrWhiteSpace(code)) throw new InvalidOperationException(LocalizationKeys.ItemCodeRequired);
                if (string.IsNullOrWhiteSpace(row.ItemName1)) throw new InvalidOperationException(LocalizationKeys.ItemNameRequired);
                if (!result.TryAdd(code, row)) throw new InvalidOperationException(LocalizationKeys.DuplicateItemCode);
            }
            return result;
        }
        var before = Index(beforeRows);
        var after = Index(afterRows);
        var codes = before.Keys.Union(after.Keys, StringComparer.OrdinalIgnoreCase).ToList();
        var session = await _context.InventorySessions.FirstOrDefaultAsync(x => x.Id == sessionId && !x.IsDeleted, cancellationToken);
        if (session == null) return false;
        var branch = await _context.Branches.FirstOrDefaultAsync(x => x.Id == session.BranchId, cancellationToken);
        var store = await _context.Stores.FirstOrDefaultAsync(x => x.Id == session.StoreId, cancellationToken);
        if (branch == null || store == null) throw new InvalidOperationException(LocalizationKeys.Store.NotFound);
        ValidateSelectedLocation(beforeRows, branch, store, LocalizationKeys.Excel.BeforeFile);
        ValidateSelectedLocation(afterRows, branch, store, LocalizationKeys.Excel.AfterFile);
        var items = await _context.Items.AsNoTracking().Where(x => codes.Contains(x.ItemCode) && !x.IsDeleted)
            .Select(x => new { x.Id, x.ItemCode, x.UnitId }).ToListAsync(cancellationToken);
        var itemMap = items.ToDictionary(x => x.ItemCode, StringComparer.OrdinalIgnoreCase);
        if (codes.Any(x => !itemMap.ContainsKey(x)))
            throw new InvalidOperationException(LocalizationKeys.ItemCodeRequired);
        var replacements = new List<InventoryDetail>();
        foreach (var code in codes){
            before.TryGetValue(code, out var b);
            after.TryGetValue(code, out var a);
            var item = itemMap[code];
            decimal? qb = b?.Quantity, qa = a?.Quantity, pb = b?.Price, pa = a?.Price;
            decimal? vb = qb.HasValue && pb.HasValue ? qb * pb : null;
            decimal? va = qa.HasValue && pa.HasValue ? qa * pa : null;
            decimal? qd = qb.HasValue && qa.HasValue ? qa - qb : null;
            decimal? vd = vb.HasValue && va.HasValue ? va - vb : null;
            // Keep missing-side fields null for existing AfterOnly/BeforeOnly filters.
            // For an explicitly empty snapshot, the missing side contributes zero to the difference.
            if (beforeRows.Count == 0 || afterRows.Count == 0)
            {
                qd = (qa ?? 0m) - (qb ?? 0m);
                vd = (va ?? 0m) - (vb ?? 0m);
            }
            var status = b == null ? "AfterOnly" : a == null ? "BeforeOnly" : qd == 0 ? "NoDifference" : qd > 0 ? "Increase" : "Decrease";
            var description = b == null ? LocalizationKeys.Inventory.ItemExistsAfterOnly
                : a == null ? LocalizationKeys.Inventory.ItemExistsBeforeOnly
                : !item.UnitId.HasValue ? LocalizationKeys.Unit.FirstUnitNotDefined : null;
            replacements.Add(new InventoryDetail{
                InventorySessionId = sessionId, ItemId = item.Id,
                QuantityBefore = qb, QuantityAfter = qa, QuantityDifference = qd,
                ConsumerPriceBefore = pb, ConsumerPriceAfter = pa,
                BeforeValue = vb, AfterValue = va, ValueDifference = vd,
                Status = status, Description = description
            });
        }
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var oldDetails = await _context.InventoryDetails.Where(x => x.InventorySessionId == sessionId).ToListAsync(cancellationToken);
        _context.InventoryDetails.RemoveRange(oldDetails);
        await _context.SaveChangesAsync(cancellationToken);
        _context.InventoryDetails.AddRange(replacements);
        var oldBefore = session.BeforeFileName;
        var oldAfter = session.AfterFileName;
        session.BeforeFileName = request.BeforeFileName;
        session.AfterFileName = request.AfterFileName;
        await _context.SaveChangesAsync(cancellationToken);
        await _links.SyncSessionAsync(sessionId, cancellationToken);

        await _auditLogService.LogAsync("ReplaceExcel", "InventorySession", sessionId.ToString(),
            System.Text.Json.JsonSerializer.Serialize(new { oldBefore, oldAfter, newBefore = request.BeforeFileName, newAfter = request.AfterFileName, rows = replacements.Count }),
            cancellationToken: cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static void ValidateFile(
        Stream? stream,
        string? fileName)
    {
        if (stream == null)
            throw new ArgumentNullException(
                nameof(stream));

        if (!stream.CanRead ||
            !stream.CanSeek ||
            stream.Length == 0)
            throw new InvalidOperationException(
                LocalizationKeys.Excel.InvalidFile);

        if (string.IsNullOrWhiteSpace(fileName))
            throw new InvalidOperationException(
                LocalizationKeys.Excel.InvalidFile);
    }

    private static List<InventoryExcelRow> ReadExcel(
        Stream stream, string role)
    {
        stream.Position = 0;
        try { return ExcelReader.Read(stream); }
        catch (ExcelHeaderException ex){ ex.FileRole = role; throw; }
    }

    private static int DetectHeader(
        Stream stream)
    {
        stream.Position = 0;

        using var workbook =
            new XLWorkbook(stream);

        var worksheet =
            workbook.Worksheets.FirstOrDefault();

        if (worksheet == null)
            throw new InvalidOperationException(
                LocalizationKeys.Excel.NoWorksheet);

        var (headerRow, _) =
            ExcelHeaderDetector.Detect(worksheet);

        return headerRow;
    }

    private static void ValidateExcelRows(
        IReadOnlyList<InventoryExcelRow> rows,
        int headerRow)
    {
        var validation =
            ExcelValidator.Validate(
                rows,
                headerRow);

        if (!validation.IsValid)
            throw new InvalidOperationException(
                LocalizationKeys.Excel.InvalidHeaders);

        var locationValidation =
            InventoryLocationValidator.Validate(
                rows,
                headerRow);

        if (!locationValidation.IsValid)
            throw new InvalidOperationException(
                LocalizationKeys.Excel.InvalidFile);
    }

    private static void ValidateSelectedLocation(IReadOnlyList<InventoryExcelRow> rows, Branch branch, Store store, string fileRole)
    {
        var branches = rows.Where(x => !string.IsNullOrWhiteSpace(x.Branch)).Select(x => x.Branch!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var stores = rows.Where(x => !string.IsNullOrWhiteSpace(x.Store)).Select(x => x.Store!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (branches.Any(x => !InventoryLocationValidator.NamesMatch(x, branch.BranchNameArabic)))
            throw new FluentValidation.ValidationException(new[] { new FluentValidation.Results.ValidationFailure(fileRole, LocalizationKeys.Branch.NotMatch) });

        if (stores.Any(x => !InventoryLocationValidator.NamesMatch(x, store.StoreNameArabic)))
            throw new FluentValidation.ValidationException(new[] { new FluentValidation.Results.ValidationFailure(fileRole, LocalizationKeys.Store.NotMatch) });
    }

    private static string NormalizeStoreName(string? name){
        return string.Join(" ", (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
    private async Task<string>
        GenerateSessionNumberAsync(
            CancellationToken cancellationToken)
    {
        var prefix =
            $"INV-{DateTime.Now:yyyyMMdd}";

        var lastSession =
            await _context.InventorySessions
                .Where(x =>
                    x.SessionNumber.StartsWith(prefix))
                .OrderByDescending(x =>
                    x.SessionNumber)
                .Select(x =>
                    x.SessionNumber)
                .FirstOrDefaultAsync(
                    cancellationToken);

        var nextNumber = 1;

        if (!string.IsNullOrWhiteSpace(lastSession))
        {
            var parts =
                lastSession.Split('-');

            if (parts.Length == 3 &&
                int.TryParse(
                    parts[2],
                    out var number))
            {
                nextNumber = number + 1;
            }
        }

        return $"{prefix}-{nextNumber:D4}";
    }
}
