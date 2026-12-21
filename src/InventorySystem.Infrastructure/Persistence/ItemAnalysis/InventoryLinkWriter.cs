using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Infrastructure.Persistence.ItemAnalysis;

// The import and link refresh must use the same SQL connection and transaction.
public sealed class InventoryLinkWriter(IApplicationDbContext inventory) : IInventoryLinkWriter
{
    public async Task SyncSessionAsync(int sessionId, CancellationToken ct)
    {
        if (sessionId <= 0 || inventory.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Expected an active inventory transaction.");

        await inventory.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC ItemAnalysis.SyncInventoryLinks @SessionId={sessionId}", ct);
    }
}
