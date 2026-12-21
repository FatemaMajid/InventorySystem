using InventorySystem.Application.Features.InventorySessions.Queries;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;

public class GetInventoryComparisonResponse
{
    public int ScopeSessionCount { get; init; }
    public IReadOnlyList<InventorySessionDataState> ScopeDataStates { get; init; } = Array.Empty<InventorySessionDataState>();
    public object? FilteredTotals { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches.PotentialMatchPair>? Pairs { get; init; }
    public IReadOnlyList<InventoryComparisonItem> Items { get; init; } =
        Array.Empty<InventoryComparisonItem>();

    public IReadOnlyList<InventoryComparisonUnit> AvailableUnits { get; init; } = Array.Empty<InventoryComparisonUnit>();
    public bool HasItemsWithoutUnit { get; init; }

    public int TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }

    public int TotalPages =>
        PageSize > 0
            ? (int)Math.Ceiling(
                (double)TotalCount / PageSize)
            : 0;
}

public class InventoryComparisonItem
{
    public int InventoryDetailId { get; init; }
    public int InventoryType { get; init; }

    public int ItemId { get; init; }
    public string? BranchName { get; init; }
    public string? BranchNameEnglish { get; init; }
    public string? StoreName { get; init; }
    public string? StoreNameEnglish { get; init; }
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

    public decimal? DifferencePercentage { get; init; }
    public bool UnitNotDefined { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Description { get; init; }
}
public class InventoryComparisonUnit
{
    public int UnitId { get; init; }
    public string UnitNameArabic { get; init; } = string.Empty;
    public string? UnitNameEnglish { get; init; }
}
