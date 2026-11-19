using InventorySystem.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InventorySystem.Application.Common.Transactions;

internal static class FinancialCommitOutcomeVerifier{
    public static async Task<bool> WasCommittedAsync(IServiceScopeFactory scopeFactory,
        string action, string entityId, string marker){
        // A new DI scope creates a fresh DbContext/connection. Never query the failed transaction.
        // Verification is read-only and deliberately uses a fresh cancellation-independent request.
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        return await context.AuditLogs.AsNoTracking().AnyAsync(x =>
            x.Action == action && x.Entity == "FinancialPeriod" &&
            x.EntityId == entityId && x.Status == "Success" &&
            x.Details != null && x.Details.Contains("CommitMarker=" + marker),
            CancellationToken.None);
    }
}
