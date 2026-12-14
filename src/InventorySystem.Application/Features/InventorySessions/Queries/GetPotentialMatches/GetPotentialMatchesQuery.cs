using MediatR;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;

public record GetPotentialMatchesQuery(int SessionId, int PageNumber = 1, int PageSize = 20) : IRequest<GetPotentialMatchesResponse>;

public class GetPotentialMatchesResponse{
    public IReadOnlyList<PotentialMatchPair> Items { get; init; } = Array.Empty<PotentialMatchPair>();
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<int> MatchedDetailIds { get; init; } = Array.Empty<int>();
    public long TotalCount { get; init; }
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public decimal TolerancePercent { get; init; } = 25m;
}

public class PotentialMatchPair{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? BranchName { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? StoreName { get; set; }
    public string? SurplusItemName2 { get; set; }
    public string? DeficitItemName2 { get; set; }

    public int SurplusDetailId { get; init; }
    public int DeficitDetailId { get; init; }
    public string SurplusItemCode { get; init; } = string.Empty;
    public string SurplusItemName { get; init; } = string.Empty;
    public string DeficitItemCode { get; init; } = string.Empty;
    public string DeficitItemName { get; init; } = string.Empty;
    public decimal SurplusQuantity { get; init; }
    public decimal DeficitQuantity { get; init; }
    public decimal QuantityGap { get; init; }
    public decimal DifferencePercent { get; init; }
    public int UnitId { get; init; }
    public string UnitNameArabic { get; init; } = string.Empty;
    public string? UnitNameEnglish { get; init; }
}
