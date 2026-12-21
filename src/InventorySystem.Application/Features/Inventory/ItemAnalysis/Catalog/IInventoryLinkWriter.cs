namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;

public interface IInventoryLinkWriter
{
    Task SyncSessionAsync(int sessionId, CancellationToken ct);
}
