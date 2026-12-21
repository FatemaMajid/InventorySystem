using MediatR;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;

public record GetInventoryComparisonQuery(
    int SessionId,
    string? ItemCode = null,
    string? ItemName = null,
    int? CategoryId = null,
    int? UnitId = null,
    bool WithoutUnit = false,
    string? Status = null,
    int PageNumber = 1,
    int PageSize = 20,
    string SortBy = "ItemCode",
    bool Descending = false,
    bool PairView = false,
    string? MerchandiseType = null,
    bool ReviewOnly = false,
    string? CatalogSelection = null
) : IRequest<GetInventoryComparisonResponse>{
    public GetConsolidatedDashboardQuery? Scope { get; init; }
    public string Language { get; init; } = "ar";
}
