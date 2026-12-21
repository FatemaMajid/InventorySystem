using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Domain.Inventory.Catalog;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Reviews;

public record AcceptReview(int DetailId, string Signature, string Note) : IRequest<bool>;

public sealed class AcceptReviewHandler(
    ICatalogContext catalog, IApplicationDbContext db, ICurrentUserService user)
    : IRequestHandler<AcceptReview, bool>
{
    public async Task<bool> Handle(AcceptReview request, CancellationToken ct)
    {
        if (!user.IsManager || user.UserId is not int reviewer ||
            string.IsNullOrWhiteSpace(request.Note) || request.Note.Length > 400)
            return false;

        if (request.Note.StartsWith("[V87:", StringComparison.Ordinal))
        {
            var end = request.Note.IndexOf("] ", StringComparison.Ordinal);
            if (end < 0) return false;
            var kind = request.Note[5..end];
            if (kind is not ("valid" or "wrong" or "missing" or "location" or "pending" or "other")) return false;
            if ((kind is "valid" or "other") && string.IsNullOrWhiteSpace(request.Note[(end + 2)..])) return false;
        }

        var item = await db.InventoryDetails.AsNoTracking()
            .Where(d => d.Id == request.DetailId && !d.InventorySession!.IsDeleted
                && d.InventorySession.Status == "Completed")
            .Project()
            .SingleOrDefaultAsync(ct);
        if (item is null) return false;

        var index = await CatalogIndex.Load(catalog, ct);
        var link = await catalog.Links.AsNoTracking()
            .SingleOrDefaultAsync(l => l.DetailId == request.DetailId, ct);
        var current = index.Classify(item, new Dictionary<int, List<ReviewDecision>>(), link);
        if (current.LocationStatus != "Linked") return false;
        if (current.Signature != request.Signature) return false;

        catalog.Reviews.Add(new ReviewDecision
        {
            DetailId = request.DetailId,
            LiveDetailId = request.DetailId,
            Signature = current.Signature,
            ReviewerId = reviewer,
            Note = request.Note.Trim(),
            ReviewedUtc = DateTime.UtcNow
        });
        await catalog.SaveChangesAsync(ct);
        return true;
    }
}
