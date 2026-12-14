using InventorySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

public sealed record InventorySessionDataState(int Id, int BranchId, int StoreId, string? BranchName, string? BranchNameEnglish, string? StoreName, string? StoreNameEnglish, string DataState);

public static class InventoryDataState
{
    // Presence of item records, not arithmetic totals: a zero quantity is still a recorded value.
    public static string Classify(bool before, bool after) => (before, after) switch
    {
        (false, false) => "BothEmpty",
        (false, true) => "BeforeEmpty",
        (true, false) => "AfterEmpty",
        _ => "BothPresent"
    };

    public static InventorySessionDataState ForSession(InventorySession session, bool before, bool after) =>
        new(session.Id, session.BranchId, session.StoreId, session.Branch?.BranchNameArabic, session.Branch?.BranchNameEnglish,
            session.Store?.StoreNameArabic, session.Store?.StoreNameEnglish, Classify(before, after));

    internal static async Task<InventorySessionDataState[]> ForScopeAsync(InventorySession[] sessions, IQueryable<InventoryDetail> query, CancellationToken ct)
    {
        if (sessions.Length == 0) return Array.Empty<InventorySessionDataState>();
        var presence = await query.GroupBy(x => x.InventorySessionId).Select(g => new
        {
            Id = g.Key, BeforeCount = g.Count(x => x.QuantityBefore.HasValue), AfterCount = g.Count(x => x.QuantityAfter.HasValue)
        }).ToDictionaryAsync(x => x.Id, ct);
        return sessions.Select(s => ForSession(s, presence.TryGetValue(s.Id, out var p) && p.BeforeCount > 0,
            presence.TryGetValue(s.Id, out var a) && a.AfterCount > 0)).ToArray();
    }
}
