namespace InventorySystem.Domain.Inventory.Catalog;

public sealed class MainCategory
{
    public required string Code { get; init; }
    public required string Name { get; set; }
}

public sealed class SubCategory
{
    public required string Code { get; init; }
    public required string MainCode { get; init; }
    public required string Name { get; set; }
}

public sealed class PrefixRule
{
    public required string Prefix { get; init; }
    public string? MainCode { get; init; }
    public string? SubCode { get; init; }
    public string? Note { get; init; }
}

public sealed class GuideItem
{
    public required string Code { get; init; }
    public required string SubCode { get; init; }
    public required string Name { get; set; }
    public string? Alias { get; set; }
    public string? Category { get; set; }
    public string? Unit { get; set; }
}

public sealed class ReviewDecision
{
    public int Id { get; set; }
    public int DetailId { get; init; }
    public int? LiveDetailId { get; init; }
    public required string Signature { get; init; }
    public int ReviewerId { get; init; }
    public required string Note { get; init; }
    public DateTime ReviewedUtc { get; init; }
}
