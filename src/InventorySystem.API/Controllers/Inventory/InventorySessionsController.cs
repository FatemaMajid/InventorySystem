using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using InventorySystem.Application.Features.InventorySessions.Commands.UpdateInventorySession;
using InventorySystem.Application.Features.InventorySessions.Commands.DeleteInventorySession;
using InventorySystem.API.Authorization;
using InventorySystem.Application.Common.Authorization;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Common.Localization;
using InventorySystem.Application.Features.InventorySessions.Import.Confirm;
using InventorySystem.Application.Features.InventorySessions.Import.Preview;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventorySessions;
using InventorySystem.Application.Features.InventorySessions.Queries.GetAttentionItems;
using InventorySystem.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace InventorySystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventorySessionsController : ControllerBase
{
    private const long MaxExcelFileSize = 20 * 1024 * 1024;

    private static string ExcelMessage(string key) =>
        LocalizationService.Get(key, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    private readonly IMediator _mediator;
    private readonly InventoryImportPreviewService _previewService;
    private readonly InventoryImportConfirmService _confirmService;
    private readonly IDashboardExportService _dashboardExportService;
    private readonly IComparisonExportService _comparisonExportService;

    public InventorySessionsController(
        IMediator mediator,
        InventoryImportPreviewService previewService,
        InventoryImportConfirmService confirmService,
        IDashboardExportService dashboardExportService,
        IComparisonExportService comparisonExportService
        )
    {
        _mediator = mediator;
        _previewService = previewService;
        _confirmService = confirmService;
        _dashboardExportService = dashboardExportService;
        _comparisonExportService = comparisonExportService;
    }

    [HttpGet]
    [HasPermission(PermissionCodes.InventorySessionView)]
    public async Task<IActionResult> GetAll(
        [FromQuery] GetInventorySessionsQuery query)
    {
        return Ok(await _mediator.Send(query));
    }

    [HttpPut("{id:int}")]
    [HasPermission(PermissionCodes.InventorySessionEdit)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateInventorySessionRequest request, CancellationToken cancellationToken){
        if (id <= 0 || request == null || request.InventoryDate == default ||
            (request.InventoryType != InventoryType.SemiAnnual && request.InventoryType != InventoryType.Annual)) return BadRequest();
        var updated = await _mediator.Send(new UpdateInventorySessionCommand(id, request.InventoryType, request.InventoryDate), cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPut("{id:int}/excel")]
    [HasPermission(PermissionCodes.InventorySessionEdit)]
    [RequestSizeLimit(42 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    public async Task<IActionResult> ReplaceExcel(int id, IFormFile beforeFile, IFormFile afterFile, CancellationToken cancellationToken){
        if (id <= 0) return NotFound();
        if (beforeFile == null || afterFile == null || beforeFile.Length == 0 || afterFile.Length == 0 ||
            beforeFile.Length > MaxExcelFileSize || afterFile.Length > MaxExcelFileSize ||
            !string.Equals(Path.GetExtension(beforeFile.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetExtension(afterFile.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase)) return BadRequest();
        await using var beforeStream = beforeFile.OpenReadStream();
        await using var afterStream = afterFile.OpenReadStream();
        var request = new InventoryImportConfirmRequest{
            BeforeFileStream = beforeStream, BeforeFileName = beforeFile.FileName,
            AfterFileStream = afterStream, AfterFileName = afterFile.FileName
        };
        return await _confirmService.ReplaceAsync(id, request, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    [HasPermission(PermissionCodes.InventorySessionDelete)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken){
        if (id <= 0) return NotFound();
        var deleted = await _mediator.Send(new DeleteInventorySessionCommand(id), cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("{id:int}/attention")]
    [HasPermission(PermissionCodes.AttentionView)]
    public async Task<IActionResult> GetAttentionItems(
    int id,
    [FromQuery] GetAttentionItemsQuery query)
    {
        query = query with { SessionId = id };

        return Ok(await _mediator.Send(query));
    }

    [HttpGet("{id:int}/comparison")]
    [HasPermission(PermissionCodes.ComparisonView)]
    public async Task<IActionResult> GetComparison(
        int id,
        [FromQuery] GetInventoryComparisonQuery query,
        [FromQuery(Name = "sortBy")] string? requestedSort = null,
        [FromQuery(Name = "descending")] bool? requestedDescending = null)
    {
        query = query with { SessionId = id, Scope = null, SortBy = requestedSort ?? query.SortBy, Descending = requestedDescending ?? query.Descending };
        return Ok(await _mediator.Send(query));
    }

    [HttpGet("{id:int}/comparison/potential-matches")]
    [HasPermission(PermissionCodes.ComparisonView)]
    public async Task<IActionResult> GetPotentialMatches(int id,[FromQuery] GetPotentialMatchesQuery query,CancellationToken cancellationToken){
        return Ok(await _mediator.Send(query with { SessionId = id },cancellationToken));
    }

    [HttpPost("import/preview")]
    [RequestSizeLimit(22 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    [HasPermission(PermissionCodes.InventorySessionCreate)]
    public async Task<IActionResult> Preview(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.PreviewFileRequired));

        if (file.Length > MaxExcelFileSize)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.PreviewFileTooLarge));

        if (!string.Equals(
                Path.GetExtension(file.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.PreviewFileMustBeXlsx));

        await using var stream = file.OpenReadStream();

        var request = new InventoryImportPreviewRequest
        {
            FileStream = stream,
            FileName = file.FileName
        };

        return Ok(_previewService.BuildPreview(request));
    }

    [HttpPost("import/confirm")]
    [RequestSizeLimit(42 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 21 * 1024 * 1024)]
    [HasPermission(PermissionCodes.InventorySessionCreate)]
    public async Task<IActionResult> Confirm(
        IFormFile beforeFile,
        IFormFile afterFile,
        [FromQuery] InventoryType inventoryType,
        [FromForm] int branchId,
        [FromForm] int storeId)
    {
        if (beforeFile == null || beforeFile.Length == 0)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.BeforeFileRequired));

        if (afterFile == null || afterFile.Length == 0)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.AfterFileRequired));

        if (beforeFile.Length > MaxExcelFileSize)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.BeforeFileTooLarge));

        if (afterFile.Length > MaxExcelFileSize)
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.AfterFileTooLarge));

        if (!string.Equals(
                Path.GetExtension(beforeFile.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.BeforeFileMustBeXlsx));

        if (!string.Equals(
                Path.GetExtension(afterFile.FileName),
                ".xlsx",
                StringComparison.OrdinalIgnoreCase))
            return BadRequest(ExcelMessage(LocalizationKeys.Excel.AfterFileMustBeXlsx));

        await using var beforeStream = beforeFile.OpenReadStream();
        await using var afterStream = afterFile.OpenReadStream();

        var request = new InventoryImportConfirmRequest
        {
            BeforeFileStream = beforeStream,
            BeforeFileName = beforeFile.FileName,
            AfterFileStream = afterStream,
            AfterFileName = afterFile.FileName,
            InventoryType = inventoryType,
            BranchId = branchId,
            StoreId = storeId
        };

        return Ok(await _confirmService.ConfirmAsync(request));
    }

    private static bool ValidScope(int year, InventoryType inventoryType, int? branchId, int? storeId, string? storeType) =>
        year >= 1900 && year <= 9998
        && (inventoryType == InventoryType.Annual || inventoryType == InventoryType.SemiAnnual)
        && (!branchId.HasValue || branchId > 0)
        && (!storeId.HasValue || storeId > 0)
        && string.IsNullOrEmpty(storeType); // Reject obsolete type filters instead of widening the scope.

    private static bool TryBranches(string? raw,int? branchId,int? storeId,out int[] ids){
        ids = Array.Empty<int>();
        if (raw == null) return true;
        if (branchId.HasValue || raw.Length > 2000) return false;
        var parsed = new List<int>();
        foreach (var token in raw.Split(',')) {
            if (!int.TryParse(token,out var id) || id <= 0) return false;
            parsed.Add(id);
        }
        ids = parsed.Distinct().ToArray();
        return ids.Length > 0 && (!storeId.HasValue || ids.Length == 1);
    }

    [HttpGet("comparison/consolidated/overview")]
    [HasPermission(PermissionCodes.ComparisonView)]
    public async Task<IActionResult> GetConsolidatedOverview(int year,InventoryType inventoryType,int? branchId,int? storeId,string? storeType,string? branchIds,string? storeIds,CancellationToken cancellationToken){
        if(!ValidScope(year,inventoryType,branchId,storeId,storeType) || !TryBranches(branchIds,branchId,storeId,out var ids) || !TryBranches(storeIds,storeId,null,out var selectedStores) || (selectedStores.Length > 0 && !string.IsNullOrEmpty(storeType))) return BadRequest();
        return Ok(await _mediator.Send(new GetConsolidatedDashboardQuery(year,inventoryType,branchId,storeId,null,ids,true,selectedStores),cancellationToken));
    }

    [HttpGet("comparison/consolidated")]
    [HasPermission(PermissionCodes.ComparisonView)]
    public async Task<IActionResult> GetConsolidatedComparison(int year,InventoryType inventoryType,int? branchId,int? storeId,string? storeType,string? branchIds,string? storeIds,[FromQuery] GetInventoryComparisonQuery query,CancellationToken cancellationToken){
        if(!ValidScope(year,inventoryType,branchId,storeId,storeType) || !TryBranches(branchIds,branchId,storeId,out var ids) || !TryBranches(storeIds,storeId,null,out var selectedStores) || (selectedStores.Length > 0 && !string.IsNullOrEmpty(storeType))) return BadRequest();
        var scope = new GetConsolidatedDashboardQuery(year,inventoryType,branchId,storeId,null,ids,StoreIds:selectedStores);
        return Ok(await _mediator.Send(query with { SessionId = 0, Scope = scope, PageSize = Math.Clamp(query.PageSize,1,300) },cancellationToken));
    }

    [HttpGet("comparison/consolidated/export/{format}")]
    [HasPermission(PermissionCodes.ComparisonExport)]
    public async Task<IActionResult> ExportConsolidatedComparison(string format,int year,InventoryType inventoryType,int? branchId,int? storeId,string? storeType,string? branchIds,string? storeIds,[FromQuery] GetInventoryComparisonQuery query,string language = "ar",CancellationToken cancellationToken = default, [FromQuery] bool summaryOnly = false){
        if(!ValidScope(year,inventoryType,branchId,storeId,storeType) || !TryBranches(branchIds,branchId,storeId,out var ids) || !TryBranches(storeIds,storeId,null,out var selectedStores) || (selectedStores.Length > 0 && !string.IsNullOrEmpty(storeType)) || format is not ("excel" or "pdf" or "executive" or "recommendations")) return BadRequest();
        var scope = new GetConsolidatedDashboardQuery(year,inventoryType,branchId,storeId,null,ids,StoreIds:selectedStores);
        if(format is "executive" or "recommendations"){
            var report = await _dashboardExportService.ExportConsolidatedAsync(scope,format,language,cancellationToken);
            return File(report,"application/pdf",ConsolidatedReportName(await _dashboardExportService.ConsolidatedFileNameAsync(scope,format,language,false,null,cancellationToken),language,format));
        }
        var reportFormat = format == "pdf" && summaryOnly ? "filtered-summary" : format;
        var file = await _dashboardExportService.ExportConsolidatedComparisonAsync(query with { SessionId = 0, Scope = scope, PageNumber = 1, PageSize = 0, Language = language == "en" ? "en" : "ar" },reportFormat,language,cancellationToken);
        return File(file,format == "excel" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "application/pdf",await _dashboardExportService.ConsolidatedFileNameAsync(scope,reportFormat,language,true,query.Status,cancellationToken,query));
    }

    [HttpGet("dashboard/consolidated")]
    [HasPermission(PermissionCodes.DashboardView)]
    public async Task<IActionResult> GetConsolidatedDashboard(int year, InventoryType inventoryType, int? branchId, int? storeId, string? storeType, int? half, string? branchIds, string? storeIds, CancellationToken cancellationToken, bool combineTypes = false){
        if (!ValidScope(year,inventoryType,branchId,storeId,storeType) || !TryBranches(branchIds,branchId,storeId,out var ids) || !TryBranches(storeIds,storeId,null,out var selectedStores) || (selectedStores.Length > 0 && !string.IsNullOrEmpty(storeType))) return BadRequest();
        return Ok(await _mediator.Send(new GetConsolidatedDashboardQuery(year, inventoryType, branchId, storeId, null,ids,StoreIds:selectedStores,CombineTypes:combineTypes), cancellationToken));
    }

    [HttpGet("dashboard/consolidated/export/{format}")]
    [HasPermission(PermissionCodes.DashboardExport)]
    public async Task<IActionResult> ExportConsolidatedDashboard(string format, int year, InventoryType inventoryType, int? branchId, int? storeId, string? storeType, int? half, string? branchIds, string? storeIds, string language = "ar",bool combineTypes = false,CancellationToken cancellationToken = default){
        if (!ValidScope(year,inventoryType,branchId,storeId,storeType) || !TryBranches(branchIds,branchId,storeId,out var ids) || !TryBranches(storeIds,storeId,null,out var selectedStores) || (selectedStores.Length > 0 && !string.IsNullOrEmpty(storeType))) return BadRequest();
        if (format is not ("excel" or "pdf" or "executive" or "recommendations")) return BadRequest();
        var scope = new GetConsolidatedDashboardQuery(year,inventoryType,branchId,storeId,null,ids,StoreIds:selectedStores,CombineTypes:combineTypes);
        var file = await _dashboardExportService.ExportConsolidatedAsync(scope,format,language,cancellationToken);
        var name = await _dashboardExportService.ConsolidatedFileNameAsync(scope,format,language,false,null,cancellationToken);
        return File(file,format == "excel" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "application/pdf",ConsolidatedReportName(name,language,format));
    }

    [HttpGet("{id:int}/dashboard")]
    [HasPermission(PermissionCodes.DashboardView)]
    public async Task<IActionResult> GetDashboard(int id)
    {
        var query = new GetInventoryDashboardQuery(id);
        return Ok(await _mediator.Send(query));
    }

    [HttpGet("{id:int}/dashboard/export/excel")]
    [HasPermission(PermissionCodes.DashboardExport)]
    public async Task<IActionResult> ExportDashboardExcel(
        int id,
        [FromQuery] string language = "ar",
        CancellationToken cancellationToken = default)
    {
        language = language.ToLowerInvariant();

        if (language != "ar" && language != "en")
            language = "ar";

        var file = await _dashboardExportService.ExportExcelAsync(
            id,
            language,
            cancellationToken);

        var fileName = await _dashboardExportService.DashboardFileNameAsync(id,"xlsx",language,cancellationToken);

        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    private static string ConsolidatedReportName(string name,string language,string format) => format == "recommendations" ? (language == "en" ? "Recommendations_" : "التحليل_والتوصيات_") + name : format == "executive" ? ExecutiveName(name,language) : name;
    private static string ExecutiveName(string name,string language) => (language == "en" ? "Executive_" : "الإداري_المختصر_") + name;

    [HttpGet("{id:int}/dashboard/export/recommendations")]
    [HasPermission(PermissionCodes.DashboardExport)]
    public async Task<IActionResult> ExportDashboardRecommendations(int id,string language = "ar",CancellationToken cancellationToken = default){
        language = language == "en" ? "en" : "ar";
        var report = await _dashboardExportService.ExportRecommendationsAsync(id,language,cancellationToken);
        var name = await _dashboardExportService.DashboardFileNameAsync(id,"pdf",language,cancellationToken);
        return File(report,"application/pdf",ConsolidatedReportName(name,language,"recommendations"));
    }

    [HttpGet("{id:int}/dashboard/export/executive")]
    [HasPermission(PermissionCodes.DashboardExport)]
    public Task<IActionResult> ExportDashboardExecutive(int id,string language = "ar",CancellationToken cancellationToken = default)
        => ExecutiveReport(id,language,cancellationToken);

    [HttpGet("{id:int}/comparison/export/executive")]
    [HasPermission(PermissionCodes.ComparisonExport)]
    public Task<IActionResult> ExportComparisonExecutive(int id,string language = "ar",CancellationToken cancellationToken = default)
        => ExecutiveReport(id,language,cancellationToken);

    private async Task<IActionResult> ExecutiveReport(int id,string language,CancellationToken cancellationToken){
        language = language == "en" ? "en" : "ar";
        var report = await _dashboardExportService.ExportExecutiveAsync(id,language,cancellationToken);
        var name = await _dashboardExportService.DashboardFileNameAsync(id,"pdf",language,cancellationToken);
        return File(report,"application/pdf",ExecutiveName(name,language));
    }

    [HttpGet("{id:int}/dashboard/export/pdf")]
    [HasPermission(PermissionCodes.DashboardExport)]
    public async Task<IActionResult> ExportDashboardPdf(
        int id,
        [FromQuery] string language = "ar",
        CancellationToken cancellationToken = default)
    {
        language = language.ToLowerInvariant();

        if (language != "ar" && language != "en")
            language = "ar";

        var file = await _dashboardExportService.ExportPdfAsync(
            id,
            language,
            cancellationToken);

        var fileName = await _dashboardExportService.DashboardFileNameAsync(id,"pdf",language,cancellationToken);

        return File(file, "application/pdf", fileName);
    }

    // ==========================================
    // Export Comparison Excel

    [HttpGet("{id:int}/comparison/export/excel")]
    [HasPermission(PermissionCodes.ComparisonExport)]
    public async Task<IActionResult> ExportComparisonExcel(
    int id,
    [FromQuery] string? itemCode,
    [FromQuery] string? itemName,
    [FromQuery] int? categoryId,
    [FromQuery] int? unitId,
    [FromQuery] string? status,
    [FromQuery] string sortBy = "ItemCode",
    [FromQuery] bool descending = false,
    [FromQuery] string language = "ar",
    CancellationToken cancellationToken = default,
        [FromQuery] bool withoutUnit = false,
        [FromQuery] string? merchandiseType = null,
        [FromQuery] bool reviewOnly = false,
        [FromQuery] string? catalogSelection = null)
    {
        language = language == "en" ? "en" : "ar";

        var file = await _comparisonExportService.ExportExcelAsync(
            id, itemCode, itemName, categoryId, unitId, status,
            sortBy, descending, language, cancellationToken, withoutUnit, merchandiseType, reviewOnly, catalogSelection);

        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            await _comparisonExportService.GetFileNameAsync(id,"xlsx",language,status,itemCode ?? itemName,unitId,withoutUnit,categoryId,cancellationToken,merchandiseType,reviewOnly: reviewOnly));
    }

    // ==========================================
    // Export Comparison PDF

    [HttpGet("{id:int}/comparison/export/pdf")]
    [HasPermission(PermissionCodes.ComparisonExport)]
    public async Task<IActionResult> ExportComparisonPdf(
        int id,
        [FromQuery] string? itemCode,
        [FromQuery] string? itemName,
        [FromQuery] int? categoryId,
        [FromQuery] int? unitId,
        [FromQuery] string? status,
        [FromQuery] string sortBy = "ItemCode",
        [FromQuery] bool descending = false,
        [FromQuery] string language = "ar",
        CancellationToken cancellationToken = default,
        [FromQuery] bool withoutUnit = false,
        [FromQuery] string? merchandiseType = null,
        [FromQuery] bool summaryOnly = false,
        [FromQuery] bool reviewOnly = false,
        [FromQuery] string? catalogSelection = null)
    {
        language = language == "en" ? "en" : "ar";

        var file = await _comparisonExportService.ExportPdfAsync(
            id, itemCode, itemName, categoryId, unitId, status,
            sortBy, descending, language, cancellationToken, withoutUnit, merchandiseType, summaryOnly, reviewOnly, catalogSelection);

        return File(
            file,
            "application/pdf",
            await _comparisonExportService.GetFileNameAsync(id,"pdf",language,status,itemCode ?? itemName,unitId,withoutUnit,categoryId,cancellationToken,merchandiseType,summaryOnly,reviewOnly, catalogSelection));
    }
}
public sealed class UpdateInventorySessionRequest{
    public InventoryType InventoryType { get; set; }
    public DateTime InventoryDate { get; set; }
}
