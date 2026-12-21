using InventorySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries;

public static class ClassificationReviewFilter
{
    public static string Label(bool ar) =>
        ar ? "تحتاج مراجعة التصنيف" : "Classification review required";

    public static async Task<IQueryable<InventoryDetail>> ApplyAsync(
        IQueryable<InventoryDetail> query,
        bool reviewOnly,
        CancellationToken cancellationToken)
    {
        if (!reviewOnly)
            return query;

        // Read only distinct item metadata; use the exact same review rules
        // as the response notes. Keep the result query in SQL for totals/paging.
        var candidates = await query
            .Select(detail => new
            {
                detail.ItemId,
                detail.Item!.ItemCode,
                detail.Item.ItemName1,
                detail.Item.ItemName2,
                CategoryArabic = detail.Item.Category == null ? null : detail.Item.Category.CategoryNameArabic,
                CategoryEnglish = detail.Item.Category == null ? null : detail.Item.Category.CategoryNameEnglish
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        var ids = MatchingItemIds(candidates.Select(item => new Candidate(
            item.ItemId, item.ItemCode, item.ItemName1, item.ItemName2,
            item.CategoryArabic, item.CategoryEnglish)));
        return ids.Length == 0
            ? query.Where(detail => false)
            : query.Where(detail => EF.Constant(ids).Contains(detail.ItemId));
    }

    public static int[] MatchingItemIds(IEnumerable<Candidate> candidates) =>
        candidates
            .Where(item => MerchandiseClassificationReview.GetReason(
                item.Code, item.Name1, item.Name2, item.CategoryArabic, item.CategoryEnglish) != null)
            .Select(item => item.ItemId)
            .Distinct()
            .ToArray();

    public sealed record Candidate(
        int ItemId,
        string? Code,
        string? Name1,
        string? Name2,
        string? CategoryArabic,
        string? CategoryEnglish);
}
