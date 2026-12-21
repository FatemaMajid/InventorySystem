using InventorySystem.Domain.Entities;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis;

public record CountLine(
    int DetailId, int Session, string Code, string Name, string? Alias,
    string? Category, string? Unit, decimal? Before, decimal? Remaining,
    decimal? BeforeValue, decimal? RemainingValue);

public record ClassifiedLine(
    CountLine Item, string Main, string Sub, string? Note, string Signature, string? Decision,
    int? ItemLocationId, string LocationStatus);

public static class CountProjection
{
    public static IQueryable<CountLine> Project(this IQueryable<InventoryDetail> query) =>
        query.Where(d => !d.IsDeleted && !d.Item!.IsDeleted)
            .Select(d => new CountLine(
                d.Id, d.InventorySessionId, d.Item!.ItemCode, d.Item.ItemName1, d.Item.ItemName2,
                d.Item.Category == null ? null : (d.Item.Category.CategoryNameArabic == ""
                    ? d.Item.Category.CategoryNameEnglish : d.Item.Category.CategoryNameArabic),
                d.Item.Unit == null ? null : d.Item.Unit.UnitNameArabic,
                d.QuantityBefore, d.QuantityAfter, d.BeforeValue, d.AfterValue));
}
