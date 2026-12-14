using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using InventorySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

public static class InventoryIndicators {
    public static bool IsDoubled(decimal? before, decimal? after) =>
        before.HasValue && before.Value > 0m && after.HasValue && after.Value == before.Value * 2m;

    public static bool IsIndicator(string? status) =>
        string.Equals(status?.Trim(), "Doubled", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase);

    public static async Task<(HashSet<int> DetailIds, long PairCount)> OffsettingAsync(IApplicationDbContext context, IEnumerable<int> sessionIds, CancellationToken ct) {
        var matched = new HashSet<int>();
        long pairCount = 0;
        var handler = new GetPotentialMatchesQueryHandler(context);
        foreach (var id in sessionIds.Distinct()) {
            var result = await handler.Handle(new GetPotentialMatchesQuery(id, 1, 1), ct);
            matched.UnionWith(result.MatchedDetailIds);
            pairCount += result.TotalCount;
        }
        return (matched, pairCount);
    }

    public static async Task<IQueryable<InventoryDetail>> FilterAsync(IApplicationDbContext context, IQueryable<InventoryDetail> query, IEnumerable<int> sessionIds, string? status, CancellationToken ct) {
        if (string.Equals(status?.Trim(), "Doubled", StringComparison.OrdinalIgnoreCase))
            return query.Where(x => x.QuantityBefore.HasValue && x.QuantityBefore.Value > 0m && x.QuantityAfter.HasValue && x.QuantityAfter.Value == x.QuantityBefore.Value * 2m);
        if (!string.Equals(status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase)) return query;
        var (matched, _) = await OffsettingAsync(context, sessionIds, ct);
        if (matched.Count == 0) return query.Where(x => false);
        var ids = matched.ToArray();
        return query.Where(x => EF.Constant(ids).Contains(x.Id));
    }
}
