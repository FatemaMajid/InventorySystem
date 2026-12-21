namespace InventorySystem.Application.Features.InventorySessions.Queries;

public static class MerchandiseClassificationReview
{
    public const string WinterCodeSummerName = nameof(WinterCodeSummerName);
    public const string SummerCodeWinterName = nameof(SummerCodeWinterName);
    public const string DepartmentCodeNameMismatch = nameof(DepartmentCodeNameMismatch);
    public const string WinterCodeSummerCategory = nameof(WinterCodeSummerCategory);
    public const string SummerCodeWinterCategory = nameof(SummerCodeWinterCategory);
    public const string DepartmentCodeCategoryMismatch = nameof(DepartmentCodeCategoryMismatch);

    // Only explicit guide department names, not generic product descriptions.
    private static readonly IReadOnlyDictionary<string, string[]> DepartmentNames =
        new Dictionary<string, string[]>
        {
            ["1"] = ["الملابس الشتوية", "ملابس شتوية", "winter clothing"],
            ["2"] = ["الملابس الصيفية", "ملابس صيفية", "summer clothing"],
            ["24"] = ["مايو سباحة", "مايوه سباحة", "swimwear"],
            ["3"] = ["المفروشات", "furnishings"],
            ["4"] = ["الأحذية", "الاحذية", "footwear"],
            ["5"] = ["الحقائب", "bags department"],
            ["6"] = ["تعلاكة", "علاقة ملابس", "clothes hanger"],
            ["62"] = ["كارتات", "price cards"],
            ["63"] = ["ستانات", "ستاندات", "مليكان", "ملكان", "stands and mannequins"],
            ["64"] = ["قارئ باركود", "barcode reader"],
            ["65"] = ["الوجبات", "meals department"],
            ["66"] = ["رفوف ومقاطع ديكور", "shelving and decor"],
            ["7"] = ["العروض الخاصة", "special offers"],
            ["8"] = ["التحفيات", "decorative goods"],
            ["9"] = ["لوازم وألعاب الأطفال", "لوازم والعاب اطفال", "children's supplies and toys"]
        };

    // Informational only: never used in the filtering or totals calculations.
    // The same product names can legitimately occur in different guide departments.
    public static string? GetReason(
        string? code,
        string? name1,
        string? name2,
        string? categoryArabic = null,
        string? categoryEnglish = null)
    {
        var itemCode = code?.Trim() ?? "";
        var names = $"{name1} {name2}";
        // The approved furnishings exception takes priority over review hints.
        if (itemCode.StartsWith("7") && MerchandiseNameFallback.IsFurnishingOffer(itemCode, names))
            return null;

        var codeDepartment = DepartmentNames.Keys
            .OrderByDescending(prefix => prefix.Length)
            .FirstOrDefault(prefix => itemCode.StartsWith(prefix, StringComparison.Ordinal));

        // 25–29 are other codes, not summer departments.
        if (codeDepartment == "2" && itemCode.Length > 1 && itemCode[1] is >= '5' and <= '9')
            codeDepartment = "Other";

        // Check the persisted category in both languages, before checking item names.
        // Conflicting or mixed hints are not enough to assert a mismatch.
        var category = $"{categoryArabic} {categoryEnglish}";
        var categoryDepartment = GetCategoryDepartment(
            category,
            codeDepartment is "1" or "2");
        if (codeDepartment != null && categoryDepartment != null &&
            codeDepartment != categoryDepartment)
        {
            return (codeDepartment, categoryDepartment) switch
            {
                ("1", "2") => WinterCodeSummerCategory,
                ("2", "1") => SummerCodeWinterCategory,
                _ => DepartmentCodeCategoryMismatch
            };
        }

        if (codeDepartment == "1" && HasSummerName(names) && !HasWinterName(names))
            return WinterCodeSummerName;

        if (codeDepartment == "2" && HasWinterName(names) && !HasSummerName(names))
            return SummerCodeWinterName;

        // Reserved codes must not be inferred from product names.
        if (codeDepartment == "Other")
            return null;

        var namedDepartments = DepartmentNames
            .Where(group => group.Value.Any(term => names.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Select(group => group.Key)
            .ToArray();

        // Groups 6 and 62–66 are separate catalog departments.
        if (codeDepartment != null && namedDepartments.Length == 1 &&
            codeDepartment != namedDepartments[0])
            return DepartmentCodeNameMismatch;

        return null;
    }

    private static readonly IReadOnlyDictionary<string, string[]> CategoryAliases =
        new Dictionary<string, string[]>
        {
            ["3"] = ["مفروشات"],
            ["4"] = ["أحذية", "احذية", "احذيه"],
            ["5"] = ["حقائب"],
            ["7"] = ["عروض خاصة"],
            ["8"] = ["تحفيات"],
            ["9"] = ["لوازم وألعاب أطفال", "لوازم والعاب اطفال"]
        };

    private static string? GetCategoryDepartment(
        string category,
        bool reviewSeason)
    {
        var matches = DepartmentNames
            .Where(group => group.Value.Any(term =>
                category.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Select(group => group.Key)
            .ToHashSet();

        foreach (var group in CategoryAliases)
        {
            if (group.Value.Any(term =>
                category.Contains(term, StringComparison.OrdinalIgnoreCase)))
                matches.Add(group.Key);
        }

        // Seasonal descriptions are relevant only to clothing departments.
        // Footwear and other departments can contain seasonal products.
        if (reviewSeason && matches.Count == 0)
        {
            if (HasSummerName(category) ||
                category.Contains("صيف", StringComparison.OrdinalIgnoreCase))
            {
                matches.Add("2");
            }

            if (HasWinterName(category) ||
                category.Contains("شتاء", StringComparison.OrdinalIgnoreCase))
            {
                matches.Add("1");
            }
        }

        return matches.Count == 1 ? matches.Single() : null;
    }

    private static bool HasSummerName(string names) =>
        names.Contains("صيفي", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("صيفى", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("summer", StringComparison.OrdinalIgnoreCase);

    private static bool HasWinterName(string names) =>
        names.Contains("شتوي", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("شتوى", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("شتائي", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("شتائى", StringComparison.OrdinalIgnoreCase) ||
        names.Contains("winter", StringComparison.OrdinalIgnoreCase);

    public static string AppendToStatus(string status, string? reason, bool ar)
    {
        var note = reason switch
        {
            WinterCodeSummerName => ar
                ? "تحتاج مراجعة: رقم صنف شتوي واسم صيفي"
                : "Review: winter code, summer name",
            SummerCodeWinterName => ar
                ? "تحتاج مراجعة: رقم صنف صيفي واسم شتوي"
                : "Review: summer code, winter name",
            WinterCodeSummerCategory => ar
                ? "تحتاج مراجعة: رقم صنف شتوي وتصنيف صيفي"
                : "Review: winter code, summer category",
            SummerCodeWinterCategory => ar
                ? "تحتاج مراجعة: رقم صنف صيفي وتصنيف شتوي"
                : "Review: summer code, winter category",
            DepartmentCodeCategoryMismatch => ar
                ? "تحتاج مراجعة: التصنيف لا يطابق قسم رقم الصنف"
                : "Review: category differs from code department",
            DepartmentCodeNameMismatch => ar
                ? "تحتاج مراجعة: الاسم لا يطابق قسم رقم الصنف"
                : "Review: name differs from code department",
            _ => null
        };
        return note == null ? status : $"{status}\n{note}";
    }
}
