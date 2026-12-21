using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis;

public sealed record ItemAnalysisQuery(int Year, int Type) : IRequest<AnalysisSnapshot>;

public record Location(int Id, string Code, string Arabic, string? English, string? Parent);
public record CountSession(int Id, int Branch, int Store, DateTime Date, int Type);
public record AnalysisSnapshot(
    List<Location> Branches, List<Location> Stores,
    CountSession[] Sessions, ClassifiedLine[] Items, Guide Guide, bool CanManage);

public sealed class ItemAnalysisHandler(
    IApplicationDbContext db, ICatalogContext catalog, ICurrentUserService user)
    : IRequestHandler<ItemAnalysisQuery, AnalysisSnapshot>
{
    public async Task<AnalysisSnapshot> Handle(ItemAnalysisQuery request, CancellationToken ct)
    {
        var start = new DateTime(request.Year, 1, 1);
        var end = start.AddYears(1);

        var branches = await db.Branches.AsNoTracking()
            .Where(b => !b.IsDeleted && b.IsActive)
            .Select(b => new Location(b.Id, b.BranchCode, b.BranchNameArabic, b.BranchNameEnglish, null))
            .ToListAsync(ct);

        var stores = await db.Stores.AsNoTracking()
            .Where(s => !s.IsDeleted && s.IsActive && s.StoreCode != "0")
            .Select(s => new Location(s.Id, s.StoreCode, s.StoreNameArabic, s.StoreNameEnglish, s.BranchCode))
            .ToListAsync(ct);

        var sessions = await db.InventorySessions.AsNoTracking()
            .Where(s => !s.IsDeleted && s.Status == "Completed"
                && s.InventoryDate >= start && s.InventoryDate < end
                && (request.Type == 0 || (int)s.InventoryType == request.Type))
            .Select(s => new CountSession(s.Id, s.BranchId, s.StoreId, s.InventoryDate, (int)s.InventoryType))
            .ToListAsync(ct);

        // Keep one snapshot per store even when both inventory types are selected.
        var latest = sessions
            .Where(s => branches.Any(b => b.Id == s.Branch &&
                stores.Any(w => w.Id == s.Store && w.Parent == b.Code)))
            .GroupBy(s => s.Store)
            .Select(g => g.OrderByDescending(s => s.Date).ThenByDescending(s => s.Id).First())
            .ToArray();

        var ids = latest.Select(s => s.Id).ToArray();
        var index = await CatalogIndex.Load(catalog, ct);
        var items = await db.InventoryDetails.AsNoTracking()
            .Where(d => ids.Contains(d.InventorySessionId))
            .Project()
            .ToListAsync(ct);

        var links = await catalog.Links.AsNoTracking()
            .Where(l => ids.Contains(l.SessionId))
            .ToDictionaryAsync(l => l.DetailId, ct);

        var reviews = (await catalog.Reviews.AsNoTracking()
            .Where(r => r.LiveDetailId.HasValue &&
                catalog.Links.Any(l => l.DetailId == r.LiveDetailId && ids.Contains(l.SessionId)))
            .ToListAsync(ct))
            .GroupBy(r => r.DetailId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return new AnalysisSnapshot(
            branches, stores, latest,
            items.Select(i => index.Classify(i, reviews, links.GetValueOrDefault(i.DetailId))).ToArray(),
            index.Data, user.IsManager);
    }
}
