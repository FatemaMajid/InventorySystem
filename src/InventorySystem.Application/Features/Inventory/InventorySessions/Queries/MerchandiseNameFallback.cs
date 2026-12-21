using System.Linq.Expressions;
using InventorySystem.Domain.Entities;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

internal static class MerchandiseNameFallback
{
    // Match unambiguous catalog terms only; generic terms such as "فرشة"
    // may also describe a brush or another product in special offers.
    private static readonly string[] FurnishingTerms =
    [
        "مفروشات", "مفرش", "مفارش", "شرشف", "شراشف", "بطاني", "لحاف",
        "ألحفة", "الحفة", "مخدة", "مخده", "مخدات", "وسادة", "وساده", "وسائد",
        "ستارة", "ستاره", "ستائر", "كاربت", "كربت", "سجاد", "دوشك",
        "مرتبة", "مرتبه", "غطاء سرير", "فرشة نفر", "فرشة سرير", "فرشة نوم",
        "خاولي", "منشفة", "منشفه", "مناشف",
        "bed sheet", "bedsheet", "bedspread", "blanket", "duvet", "pillow",
        "curtain", "mattress", "carpet", "towel"
    ];

    // These are fallback hints for unassigned codes, not overrides of known departments.
    private static readonly IReadOnlyDictionary<string, string[]> MainTerms =
        new Dictionary<string, string[]>
        {
            ["24"] = ["مايو سباحة", "مايوه سباحة", "swimwear", "swimsuit"],
            ["3"] = FurnishingTerms,
            ["4"] = ["حذاء", "احذية", "أحذية", "صندل", "شحاطة", "شحاطه", "footwear", "shoes", "sandals"],
            ["5"] = ["حقيبة", "حقيبه", "حقائب", "شنطة", "شنطه", "backpack", "handbag", "suitcase"],
            ["6"] = ["تعلاكة", "علاقة ملابس", "clothes hanger", "coat hanger"],
            ["62"] = ["كارت تسعير", "كارتات", "price tag"],
            ["63"] = ["ستانات", "ستاندات", "مليكان", "ملكان", "display stand", "mannequin"],
            ["64"] = ["قارئ باركود", "barcode reader", "barcode scanner"],
            ["65"] = ["وجبة", "وجبات", "meal"],
            ["66"] = ["رفوف", "رف مخزني", "shelving"],
            ["7"] = ["عروض خاصة", "عرض خاص", "special offer"],
            ["8"] = ["تحفيات", "تحفة", "تحفه", "زهور صناعية", "مزهرية", "decorative ornament", "vase"],
            ["9"] = ["العاب اطفال", "ألعاب أطفال", "لعبة طفل", "عربة طفل", "مقعد بيبي", "مقعد طفل", "قرطاسية", "kids toy", "baby stroller"]
        };

    private static readonly string[] SeparateSixGroups = ["62", "63", "64", "65", "66"];

    private static readonly IReadOnlyDictionary<string, Expression<Func<InventoryDetail, bool>>> Predicates =
        MainTerms.Keys.ToDictionary(key => key, BuildPredicate);

    internal static bool IsFurnishingOffer(string code, string names) =>
        code.StartsWith("7", StringComparison.Ordinal) &&
        (code.StartsWith("706", StringComparison.Ordinal) ||
            FurnishingTerms.Any(term => names.Contains(term, StringComparison.OrdinalIgnoreCase)));

    public static IQueryable<InventoryDetail> Apply(
        IQueryable<InventoryDetail> query, string type) =>
        Predicates.TryGetValue(type, out var predicate)
            ? query.Where(predicate)
            : query.Where(x => x.Item!.ItemCode.Trim().StartsWith(type));

    private static Expression<Func<InventoryDetail, bool>> BuildPredicate(string type)
    {
        Expression<Func<InventoryDetail, string>> names = detail =>
            ((detail.Item!.ItemName1 ?? "") + " " + (detail.Item.ItemName2 ?? "")).ToLower();

        var parameter = names.Parameters[0];
        var item = Expression.Property(parameter, nameof(InventoryDetail.Item));
        var code = Expression.Call(
            Expression.Property(item, nameof(Item.ItemCode)), nameof(string.Trim), null);

        Expression StartsWith(string prefix) =>
            Expression.Call(code, nameof(string.StartsWith), null, Expression.Constant(prefix));

        Expression Matches(IEnumerable<string> terms) =>
            terms.Aggregate((Expression)Expression.Constant(false), (result, term) =>
                Expression.OrElse(result, Expression.Call(
                    names.Body, nameof(string.Contains), null, Expression.Constant(term))));

        // A recognized code wins. Fallback is restricted to codes without a known
        // first digit; reserved 24–29 codes are never inferred to be summer.
        Expression unassigned = Expression.Constant(true);
        foreach (var prefix in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" })
            unassigned = Expression.AndAlso(unassigned, Expression.Not(StartsWith(prefix)));

        Expression hints = Matches(MainTerms[type]);
        foreach (var (other, terms) in MainTerms)
        {
            if (other != type)
                hints = Expression.AndAlso(hints, Expression.Not(Matches(terms)));
        }

        var matchesOfferException = Expression.OrElse(StartsWith("706"), Matches(FurnishingTerms));
        var isFurnishingOffer = Expression.AndAlso(StartsWith("7"), matchesOfferException);
        Expression primary = type switch
        {
            "3" => Expression.OrElse(StartsWith("3"), isFurnishingOffer),
            "6" => SeparateSixGroups.Aggregate(
                StartsWith("6"),
                (Expression predicate, string prefix) =>
                    Expression.AndAlso(predicate, Expression.Not(StartsWith(prefix)))),
            "7" => Expression.AndAlso(StartsWith("7"), Expression.Not(matchesOfferException)),
            _ => StartsWith(type)
        };

        var body = Expression.OrElse(primary, Expression.AndAlso(unassigned, hints));
        return Expression.Lambda<Func<InventoryDetail, bool>>(body, parameter);
    }
}
