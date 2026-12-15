namespace InventorySystem.Application.Common.Interfaces;

public interface IDashboardExportService
{
    Task<string> DashboardFileNameAsync(int sessionId,string extension,string language,CancellationToken cancellationToken);
    Task<string> ConsolidatedFileNameAsync(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.GetConsolidatedDashboardQuery query,string format,string language,bool comparison,string? status,CancellationToken cancellationToken,InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison.GetInventoryComparisonQuery? filters = null);
    Task<byte[]> ExportConsolidatedComparisonAsync(InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison.GetInventoryComparisonQuery query,string format,string language,CancellationToken cancellationToken);
    Task<byte[]> ExportConsolidatedAsync(InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard.GetConsolidatedDashboardQuery query,string format,string language,CancellationToken cancellationToken);
    Task<byte[]> ExportExcelAsync(
        int sessionId,
        string language,
        CancellationToken cancellationToken);

    Task<byte[]> ExportRecommendationsAsync(int sessionId,string language,CancellationToken cancellationToken);
    Task<byte[]> ExportExecutiveAsync(int sessionId,string language,CancellationToken cancellationToken);

    Task<byte[]> ExportPdfAsync(
        int sessionId,
        string language,
        CancellationToken cancellationToken);
}