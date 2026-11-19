namespace InventorySystem.Domain.FinancialAnalysis.Entities;

public class FinancialPeriodRequest{
    public int Id { get; set; }
    public string Owner { get; set; } = string.Empty;
    public string RequestKey { get; set; } = string.Empty;
    public string PayloadHash { get; set; } = string.Empty;
    public int? FinancialPeriodId { get; set; }
    public DateTime CreatedAt { get; set; }
}
