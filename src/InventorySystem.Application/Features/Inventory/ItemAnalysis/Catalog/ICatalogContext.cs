using InventorySystem.Domain.Inventory.Catalog;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;

public interface ICatalogContext
{
    DbSet<MainCategory> Main { get; }
    DbSet<SubCategory> Sub { get; }
    DbSet<PrefixRule> Rules { get; }
    DbSet<GuideItem> Entries { get; }
    DbSet<InventoryLink> Links { get; }
    DbSet<ReviewDecision> Reviews { get; }
    Task<int> SaveChangesAsync(CancellationToken ct);
}
