using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetAttentionItems;

public class GetAttentionItemsResponse
{
    public AttentionSummary Summary { get; init; } = new();
    public IReadOnlyList<PotentialMatchPair> Pairs { get; init; } = Array.Empty<PotentialMatchPair>();
    public IReadOnlyList<AttentionItem> Items { get; init; } =
        Array.Empty<AttentionItem>();

    public int TotalCount { get; init; }

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalPages =>
        PageSize > 0
            ? (int)Math.Ceiling(
                (double)TotalCount / PageSize)
            : 0;
}

public class AttentionItem
{
    public int InventoryDetailId { get; init; }

    public int ItemId { get; init; }

    public string ItemCode { get; init; } = string.Empty;

    public string ItemName1 { get; init; } = string.Empty;

    public string? ItemName2 { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ReviewCategoryArabic { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? ReviewCategoryEnglish { get; init; }

    public string? MerchandiseReviewReason =>
        MerchandiseClassificationReview.GetReason(
            ItemCode, ItemName1, ItemName2,
            ReviewCategoryArabic, ReviewCategoryEnglish);

    public int? CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public int? UnitId { get; init; }

    public string UnitName { get; init; } = string.Empty;

    public decimal? QuantityBefore { get; init; }

    public decimal? QuantityAfter { get; init; }

    public decimal? QuantityDifference { get; init; }

    public decimal? ConsumerPriceBefore { get; init; }

    public decimal? ConsumerPriceAfter { get; init; }

    public decimal? BeforeValue { get; init; }

    public decimal? AfterValue { get; init; }

    public decimal? ValueDifference { get; init; }

    public string AttentionType { get; set; } = string.Empty;
    public IReadOnlyList<string> AttentionTypes { get; set; } = Array.Empty<string>();
}
