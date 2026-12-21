using InventorySystem.Domain.Entities;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

public static class MerchandiseTypeFilter
{
    private static readonly IReadOnlyDictionary<string, (string Arabic, string English)> PrefixGroups =
        new Dictionary<string, (string Arabic, string English)>
        {
            ["11"] = ("بيبي شتوي", "Baby winter"),
            ["12"] = ("نسائي شتوي", "Women’s winter"),
            ["13"] = ("رجالي شتوي", "Men’s winter"),
            ["21"] = ("أطفال صيفي", "Kids’ summer"),
            ["22"] = ("نسائي صيفي", "Women’s summer"),
            ["23"] = ("رجالي صيفي", "Men’s summer"),
            ["24"] = ("مايو سباحة", "Swimwear"),
            ["3"] = ("المفروشات", "Furnishings"),
            ["4"] = ("الأحذية", "Footwear"),
            ["5"] = ("الحقائب", "Bags"),
            ["6"] = ("تعلاكة", "Hangers"),
            ["62"] = ("كارتات", "Cards"),
            ["63"] = ("ستاندات + مليكان", "Stands and mannequins"),
            ["64"] = ("قارئ باركود", "Barcode reader"),
            ["65"] = ("الوجبات", "Meals"),
            ["66"] = ("رفوف ومقاطع ديكور", "Shelving and decor"),
            ["7"] = ("العروض الخاصة", "Special offers"),
            ["8"] = ("تحفيات", "Decorative goods"),
            ["9"] = ("لوازم وألعاب أطفال", "Children’s supplies and toys"),
        };

    public static bool IsActive(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !string.Equals(value.Trim(), "All", StringComparison.OrdinalIgnoreCase);

    public static IQueryable<InventoryDetail> Apply(
        IQueryable<InventoryDetail> query, string? value)
    {
        if (!IsActive(value))
            return query;

        var type = value!.Trim().ToUpperInvariant();

        if (PrefixGroups.ContainsKey(type))
            return MerchandiseNameFallback.Apply(query, type);

        return query.Where(x =>
            (x.Item!.ItemCode.Trim().StartsWith("1")
                ? "WINTER"
                : x.Item.ItemCode.Trim().StartsWith("2")
                    && !x.Item.ItemCode.Trim().StartsWith("24")
                    && !x.Item.ItemCode.Trim().StartsWith("25")
                    && !x.Item.ItemCode.Trim().StartsWith("26")
                    && !x.Item.ItemCode.Trim().StartsWith("27")
                    && !x.Item.ItemCode.Trim().StartsWith("28")
                    && !x.Item.ItemCode.Trim().StartsWith("29")
                    ? "SUMMER" : "OTHER") == type);
    }

    public static string Heading(bool ar) => ar ? "نوع البضاعة" : "Merchandise type";

    public static string Label(string? value, bool ar)
    {
        var type = value?.Trim().ToUpperInvariant() ?? "";
        if (PrefixGroups.TryGetValue(type, out var group))
            return ar ? group.Arabic : group.English;

        return type switch
        {
            "WINTER" => ar ? "شتوي" : "Winter",
            "SUMMER" => ar ? "صيفي" : "Summer",
            "OTHER" => ar ? "أخرى" : "Other",
            _ => ar ? "الكل" : "All"
        };
    }
}
