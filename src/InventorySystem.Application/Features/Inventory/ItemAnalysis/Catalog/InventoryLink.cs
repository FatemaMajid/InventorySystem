namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;

public sealed class InventoryLink
{
    public int DetailId { get; init; }
    public int SessionId { get; init; }
    public int ItemId { get; init; }
    public int BranchId { get; init; }
    public int StoreId { get; init; }
    public int? ItemLocationId { get; init; }
    public string? RulePrefix { get; init; }
    public string? CatalogCode { get; init; }
    public required string LocationStatus { get; init; }
}
