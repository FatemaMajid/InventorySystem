using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using InventorySystem.Application.Common.Transactions;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Domain.FinancialAnalysis.Entities;
using InventorySystem.Domain.FinancialAnalysis.Enums;
using MediatR;

namespace InventorySystem.Application.Features.FinancialAnalysis.FinancialPeriods.Commands.CreateFinancialPeriod;

public class CreateFinancialPeriodCommandHandler : IRequestHandler<CreateFinancialPeriodCommand, int>{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IServiceScopeFactory? _scopeFactory;

    public CreateFinancialPeriodCommandHandler(IApplicationDbContext context,
        ICurrentUserService currentUser, IAuditLogService auditLogService,
        IServiceScopeFactory? scopeFactory = null){
        _context = context;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _scopeFactory = scopeFactory;
    }

    public async Task<int> Handle(CreateFinancialPeriodCommand request, CancellationToken cancellationToken){
        if (string.IsNullOrEmpty(request.IdempotencyKey)) return await HandleLegacyAsync(request, cancellationToken);
        return await HandleIdempotentAsync(request, cancellationToken);
    }

    private async Task<int> HandleIdempotentAsync(CreateFinancialPeriodCommand request, CancellationToken cancellationToken){
        var startDate = request.FinancialPeriod.StartDate.Date;
        var endDate = request.FinancialPeriod.EndDate.Date;
        // API requires a key; older in-process consumers continue without deduplication.
        var key = request.IdempotencyKey;
        var owner = _currentUser.Username ?? string.Empty;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{startDate:yyyy-MM-dd}|{endDate:yyyy-MM-dd}")));
        if (!string.IsNullOrEmpty(key)){
            if (!Guid.TryParse(key, out var parsed) || parsed == Guid.Empty)
                throw new ArgumentException(nameof(request.IdempotencyKey));
            key = parsed.ToString("N");
            var previous = await ResolveAsync(owner, key, hash, cancellationToken);
            if (previous.HasValue) return previous.Value;
        }
        var period = new FinancialPeriod{
            StartDate = startDate, EndDate = endDate,
            Status = FinancialPeriodStatus.Draft,
            CreatedAt = DateTime.UtcNow, CreatedBy = owner
        };
        var claim = key is null ? null : new FinancialPeriodRequest{
            RequestKey = key, Owner = owner, PayloadHash = hash, CreatedAt = DateTime.UtcNow
        };
        // Claim and business write commit atomically; unique index serializes same-key callers.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        bool commitAttempted = false;
        bool claimAttempted = false;
        var marker = Guid.NewGuid().ToString("N");
        try {
            if (claim is not null){
                _context.FinancialPeriodRequests.Add(claim);
                claimAttempted = true;
                await _context.SaveChangesAsync(cancellationToken);
            }
            _context.FinancialPeriods.Add(period);
            await _context.SaveChangesAsync(cancellationToken);
            await _auditLogService.LogAsync(action:"Create", entity:"FinancialPeriod",
                entityId:period.Id.ToString(),
                details:$"StartDate: {period.StartDate:yyyy-MM-dd}, EndDate: {period.EndDate:yyyy-MM-dd} | CommitMarker={marker}",
                cancellationToken:cancellationToken);
            if (claim is not null){
                claim.FinancialPeriodId = period.Id;
                await _context.SaveChangesAsync(cancellationToken);
            }
            commitAttempted = true;
            await transaction.CommitAsync(cancellationToken);
            return period.Id;
        }
        catch (Exception ex){
            if (!commitAttempted){
                try { await transaction.RollbackAsync(CancellationToken.None); }
                catch { /* Retain original exception */ }
            }
            if (key is not null && _scopeFactory is not null && (commitAttempted || claimAttempted)){
                try {
                    var existing = await ResolveAsync(owner, key, hash, CancellationToken.None, true);
                    if (existing.HasValue) return existing.Value;
                }
                catch (FinancialIdempotencyConflictException){ throw; }
                catch { /* Request lookup unavailable; still verify the independent commit marker. */ }
            }
            if (commitAttempted && _scopeFactory is not null){
                try {
                    if (await FinancialCommitOutcomeVerifier.WasCommittedAsync(
                        _scopeFactory,"Create",period.Id.ToString(),marker)) return period.Id;
                }
                catch { /* Keep indeterminate outcome; never claim definitive failure. */ }
            }
            if (commitAttempted) throw new FinancialCommitIndeterminateException(ex);
            throw;
        }
    }

    private async Task<int?> ResolveAsync(string owner, string key, string hash,
        CancellationToken cancellationToken, bool independent = false){
        IApplicationDbContext context = _context;
        AsyncServiceScope scope = default;
        if (independent){
            if (_scopeFactory is null) throw new InvalidOperationException();
            scope = _scopeFactory.CreateAsyncScope();
            context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        }
        try {
            var found = await context.FinancialPeriodRequests.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Owner == owner && x.RequestKey == key, cancellationToken);
            if (found is null) return null;
            if (found.PayloadHash != hash) throw new FinancialIdempotencyConflictException();
            if (found.FinancialPeriodId is null) throw new FinancialCommitIndeterminateException();
            return found.FinancialPeriodId.Value;
        }
        finally { if (independent) await scope.DisposeAsync(); }
    }

    private async Task<int> HandleLegacyAsync(
        CreateFinancialPeriodCommand request,
        CancellationToken cancellationToken)
    {
        var startDate =
            request.FinancialPeriod.StartDate.Date;

        var endDate =
            request.FinancialPeriod.EndDate.Date;

        var period =
            new FinancialPeriod
            {
                StartDate = startDate,
                EndDate = endDate,
                Status =
                    FinancialPeriodStatus.Draft,
                CreatedAt =
                    DateTime.UtcNow,
                CreatedBy =
                    _currentUser.Username
            };

        _context.FinancialPeriods.Add(period);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var commitMarker = Guid.NewGuid().ToString("N");
        bool commitAttempted = false;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.LogAsync(
                action: "Create",
                entity: "FinancialPeriod",
                entityId: period.Id.ToString(),
                details: $"StartDate: {period.StartDate:yyyy-MM-dd}, EndDate: {period.EndDate:yyyy-MM-dd} | CommitMarker={commitMarker}",
                cancellationToken: cancellationToken);

            commitAttempted = true;
            await transaction.CommitAsync(cancellationToken);
            return period.Id;
        }
        catch
        {
            if (!commitAttempted){
                try {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch {
                    // Preserve original pre-commit failure.
                }
            }
            if (commitAttempted && _scopeFactory is not null){
                var committed = await FinancialCommitOutcomeVerifier.WasCommittedAsync(
                    _scopeFactory, "Create", period.Id.ToString(), commitMarker);
                if (committed) return period.Id;
            }
            throw;
        }
    }
}
