using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

// Catalog codes, not the unrelated MasterData CategoryId, define the hierarchy.
public static class CatalogSelectionFilter
{
    public static async Task<IQueryable<InventoryDetail>> ApplyAsync(
        IQueryable<InventoryDetail> query, string? selection, ICatalogContext catalog, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(selection)) return query;
        var tokens = selection.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length > 300 || tokens.Any(x => x.Length < 3 || x.Length > 100 || x[1] != ':' || x[0] is not ('M' or 'S' or 'E')))
            throw new ArgumentException("Invalid catalog selection.");
        var main = tokens.Where(x => x[0] == 'M').Select(x => x[2..]).ToHashSet(StringComparer.Ordinal);
        var sub = tokens.Where(x => x[0] == 'S').Select(x => x[2..]).ToHashSet(StringComparer.Ordinal);
        var entries = tokens.Where(x => x[0] == 'E').Select(x => x[2..]).ToHashSet(StringComparer.Ordinal);
        var index = await CatalogIndex.Load(catalog, ct);
        var entryByCode = index.Data.Entries.ToDictionary(x => x.Code);
        // Evaluate only distinct codes from the already scoped data; no SQL schema changes.
        var codes = await query.Select(x => x.Item!.ItemCode).Distinct().ToListAsync(ct);
        var accepted = codes.Where(code =>
        {
            var normalized = CatalogIndex.Normalize(code);
            var rule = index.Resolve(normalized);
            entryByCode.TryGetValue(normalized, out var entry);
            // OR within each level (multi-select), AND across selected levels.
            // An unselected level does not restrict the result.
            return (main.Count == 0 || (rule?.MainCode != null && main.Contains(rule.MainCode))) &&
                   (sub.Count == 0 || (rule?.SubCode != null && sub.Contains(rule.SubCode))) &&
                   (entries.Count == 0 || (entry != null && entries.Contains(entry.Code)));
        }).ToArray();
        return query.Where(x => accepted.Contains(x.Item!.ItemCode));
    }
}
