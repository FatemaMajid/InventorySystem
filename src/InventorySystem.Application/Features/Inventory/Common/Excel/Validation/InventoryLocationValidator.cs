using InventorySystem.Application.Common.Excel;
using InventorySystem.Application.Common.Localization;

namespace InventorySystem.Application.Common.Excel.Validation;

public static class InventoryLocationValidator
{
    private static string[] Words(string? value){
        var normalized = new string((value ?? "").Select(c => char.IsPunctuation(c) || char.IsWhiteSpace(c) ? ' ' : c == 'ة' ? 'ه' : c == 'ى' ? 'ي' : c == 'أ' || c == 'إ' || c == 'آ' ? 'ا' : c).Where(c => c != 'ـ' && System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
    public static bool NamesMatch(string? left, string? right){
        var a = Words(left);
        var b = Words(right);
        return a.Length > 0 && b.Length > 0 && (string.Equals(string.Concat(a), string.Concat(b), StringComparison.OrdinalIgnoreCase) || a.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).SequenceEqual(b.OrderBy(x => x, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase));
    }
    private static bool HasDifferentNames(IReadOnlyList<string> names){
        return names.Any(a => names.Any(b => !NamesMatch(a, b)));
    }
    public static ExcelValidationResult Validate(
        IReadOnlyList<InventoryExcelRow> rows,
        int headerRow)
    {
        var result = new ExcelValidationResult
        {
            TotalRows = rows.Count
        };

        var branches = rows
            .Where(x => !string.IsNullOrWhiteSpace(x.Branch))
            .Select(x => x.Branch!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var stores = rows
            .Where(x => !string.IsNullOrWhiteSpace(x.Store))
            .Select(x => x.Store!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        ValidateBranches(result, branches, headerRow);
        ValidateStores(result, stores, headerRow);

        result.ValidRows =
            result.Errors.Count == 0
                ? rows.Count
                : 0;

        return result;
    }

    private static void ValidateBranches(
        ExcelValidationResult result,
        IReadOnlyList<string> branches,
        int headerRow)
    {
        if (HasDifferentNames(branches))
        {
            AddError(
                result,
                headerRow,
                LocalizationKeys.MultipleBranches);
        }
    }

    private static void ValidateStores(
        ExcelValidationResult result,
        IReadOnlyList<string> stores,
        int headerRow)
    {
        if (HasDifferentNames(stores))
        {
            AddError(
                result,
                headerRow,
                LocalizationKeys.MultipleStores);
        }
    }

    private static void AddError(
        ExcelValidationResult result,
        int rowNumber,
        string messageKey)
    {
        result.Errors.Add(new ExcelValidationError
        {
            RowNumber = rowNumber,
            MessageKey = messageKey
        });
    }
}
