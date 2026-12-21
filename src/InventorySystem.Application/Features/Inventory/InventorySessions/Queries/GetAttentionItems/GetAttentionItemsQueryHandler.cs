using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetAttentionItems;

public class GetAttentionItemsQueryHandler
    : IRequestHandler<GetAttentionItemsQuery, GetAttentionItemsResponse>
{
    private readonly IApplicationDbContext _context;

    public GetAttentionItemsQueryHandler(
        IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<GetAttentionItemsResponse> Handle(
        GetAttentionItemsQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.InventoryDetails
            .AsNoTracking()
            .Where(x =>
                x.InventorySessionId == request.SessionId &&
                !x.InventorySession!.IsDeleted &&
                !x.Item!.IsDeleted);

        query = MerchandiseTypeFilter.Apply(query, request.MerchandiseType);
        var allPairs = (await new GetPotentialMatchesQueryHandler(_context).GetAllAsync(request.SessionId,cancellationToken)).ToList();
        if (MerchandiseTypeFilter.IsActive(request.MerchandiseType))
        {
            var seasonalIds = (await query.Select(x => x.Id).ToListAsync(cancellationToken)).ToHashSet();
            allPairs = allPairs.Where(x => seasonalIds.Contains(x.SurplusDetailId) && seasonalIds.Contains(x.DeficitDetailId)).ToList();
        }
        query = await ClassificationReviewFilter.ApplyAsync(
            query, request.ReviewOnly, cancellationToken);
        if (request.ReviewOnly)
        {
            var reviewIds = (await query.Select(x => x.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
            allPairs = allPairs.Where(pair =>
                reviewIds.Contains(pair.SurplusDetailId) ||
                reviewIds.Contains(pair.DeficitDetailId)).ToList();
        }

        var matched = allPairs.SelectMany(x => new[] { x.SurplusDetailId,x.DeficitDetailId }).ToHashSet();
        var summaryRows = await query.Select(x => new GetConsolidatedDashboardQueryHandler.Row(x.Id,x.InventorySessionId,x.ItemId,x.QuantityBefore,x.QuantityAfter,x.ConsumerPriceBefore,x.ConsumerPriceAfter,x.BeforeValue,x.AfterValue,x.Item!.UnitId)).ToListAsync(cancellationToken);
        var summary = GetConsolidatedDashboardQueryHandler.AttentionFromRows(summaryRows,matched,allPairs.Count);
        var pageNumber = Math.Max(request.PageNumber,1);
        var pageSize = request.PageSize <= 0 ? 20 : Math.Clamp(request.PageSize,1,300);
        var attentionType = request.AttentionType?.Trim();
        query = ApplyFilters(query,request);
        if (attentionType == "Offsetting") {
            var matchingIds = (await query.Select(x=>x.Id).ToListAsync(cancellationToken)).ToHashSet();
            var pairs = allPairs.Where(x=>matchingIds.Contains(x.SurplusDetailId)||matchingIds.Contains(x.DeficitDetailId)).ToArray();
            return new GetAttentionItemsResponse { Summary=summary, Pairs=pairs.Skip((int)Math.Min(((long)pageNumber-1)*pageSize,pairs.Length)).Take(pageSize).ToArray(), TotalCount=pairs.Length, PageNumber=pageNumber, PageSize=pageSize };
        }
        // Reviewing all classifications also includes otherwise matched items.
        if (!request.ReviewOnly || (!string.IsNullOrWhiteSpace(attentionType) && attentionType != "All"))
        {
            query = ApplyAttentionFilter(
                query, attentionType, matched.Count == 0 ? new[] { -1 } : matched.ToArray());
        }
        query = ApplySorting(query,request).ThenBy(x=>x.Id);
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((int)Math.Min(((long)pageNumber - 1) * pageSize,totalCount))
            .Take(pageSize)
            .Select(x => new AttentionItem
            {
                InventoryDetailId = x.Id,
                ItemId = x.ItemId,

                ItemCode = x.Item!.ItemCode,
                ItemName1 = x.Item.ItemName1,
                ItemName2 = x.Item.ItemName2,

                CategoryId = x.Item.CategoryId,
                ReviewCategoryArabic = x.Item.Category != null ? x.Item.Category.CategoryNameArabic : null,
                ReviewCategoryEnglish = x.Item.Category != null ? x.Item.Category.CategoryNameEnglish : null,
                CategoryName = x.Item.Category != null
                    ? x.Item.Category.CategoryNameArabic
                    : string.Empty,

                UnitId = x.Item.UnitId,
                UnitName = x.Item.Unit != null
                    ? x.Item.Unit.UnitNameArabic
                    : string.Empty,

                QuantityBefore = x.QuantityBefore,
                QuantityAfter = x.QuantityAfter,
                QuantityDifference = x.QuantityDifference,

                ConsumerPriceBefore =
                    x.ConsumerPriceBefore,

                ConsumerPriceAfter =
                    x.ConsumerPriceAfter,

                BeforeValue = x.BeforeValue,
                AfterValue = x.AfterValue,
                ValueDifference = x.ValueDifference
            })
            .ToListAsync(cancellationToken);

        foreach (var item in items) {
            var types = new List<string>();
            if (!item.QuantityBefore.HasValue && item.QuantityAfter.HasValue) types.Add("NewlyCounted");
            if (item.QuantityBefore.HasValue && (!item.QuantityAfter.HasValue || (item.QuantityBefore != 0m && item.QuantityAfter == 0m))) types.Add("FullyDepleted");
            if (!item.UnitId.HasValue) types.Add("UnitNotDefined");
            if (item.ConsumerPriceBefore.HasValue && item.ConsumerPriceAfter.HasValue && Math.Abs(item.ConsumerPriceBefore.Value-item.ConsumerPriceAfter.Value)>=500m) types.Add("PriceChanged");
            if (InventoryIndicators.IsDoubled(item.QuantityBefore,item.QuantityAfter)) types.Add("Doubled");
            if (matched.Contains(item.InventoryDetailId)) types.Add("Offsetting");
            item.AttentionTypes=types;
            item.AttentionType=types.Contains(attentionType ?? "") ? attentionType! : types.FirstOrDefault() ?? "";
        }
        return new GetAttentionItemsResponse
        {
            Summary = summary,
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private static IQueryable<Domain.Entities.InventoryDetail> ApplyAttentionFilter(IQueryable<Domain.Entities.InventoryDetail> query,string? attentionType,int[] matched) {
        if (string.IsNullOrWhiteSpace(attentionType) || attentionType == "All") {
            return query.Where(x => (!x.QuantityBefore.HasValue && x.QuantityAfter.HasValue)
                || (x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m)))
                || !x.Item!.UnitId.HasValue
                || (x.ConsumerPriceBefore.HasValue && x.ConsumerPriceAfter.HasValue && Math.Abs(x.ConsumerPriceBefore.Value-x.ConsumerPriceAfter.Value)>=500m)
                || (x.QuantityBefore.HasValue && x.QuantityBefore.Value>0m && x.QuantityAfter.HasValue && x.QuantityAfter.Value==x.QuantityBefore.Value*2m)
                || EF.Constant(matched).Contains(x.Id));
        }
        return attentionType switch {
            "NewlyCounted" => query.Where(x=>!x.QuantityBefore.HasValue && x.QuantityAfter.HasValue),
            "FullyDepleted" => query.Where(x=>x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m))),
            "UnitNotDefined" => query.Where(x=>!x.Item!.UnitId.HasValue),
            "PriceChanged" => query.Where(x=>x.ConsumerPriceBefore.HasValue && x.ConsumerPriceAfter.HasValue && Math.Abs(x.ConsumerPriceBefore.Value-x.ConsumerPriceAfter.Value)>=500m),
            "Doubled" => query.Where(x=>x.QuantityBefore.HasValue && x.QuantityBefore.Value>0m && x.QuantityAfter.HasValue && x.QuantityAfter.Value==x.QuantityBefore.Value*2m),
            _ => query.Where(x=>false)
        };
    }

    private static IQueryable<Domain.Entities.InventoryDetail>
        ApplyFilters(
            IQueryable<Domain.Entities.InventoryDetail> query,
            GetAttentionItemsQuery request)
    {
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();

            query = query.Where(x =>
                x.Item!.ItemCode.Contains(search) ||
                x.Item.ItemName1.Contains(search) ||
                (x.Item.ItemName2 != null && x.Item.ItemName2.Contains(search)));
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.CategoryId ==
                request.CategoryId.Value);
        }

        if (request.UnitId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.UnitId ==
                request.UnitId.Value);
        }

        return query;
    }

    private static IOrderedQueryable<Domain.Entities.InventoryDetail>
        ApplySorting(
            IQueryable<Domain.Entities.InventoryDetail> query,
            GetAttentionItemsQuery request)
    {
        var sortBy = request.SortBy
            .Trim()
            .ToLowerInvariant();

        return sortBy switch
        {
            "itemname" => request.Descending
                ? query.OrderByDescending(
                    x => x.Item!.ItemName1)
                : query.OrderBy(
                    x => x.Item!.ItemName1),

            "quantitybefore" => request.Descending
                ? query.OrderByDescending(
                    x => x.QuantityBefore)
                : query.OrderBy(
                    x => x.QuantityBefore),

            "quantityafter" => request.Descending
                ? query.OrderByDescending(
                    x => x.QuantityAfter)
                : query.OrderBy(
                    x => x.QuantityAfter),

            "difference" => request.Descending
                ? query.OrderByDescending(
                    x => x.QuantityDifference)
                : query.OrderBy(
                    x => x.QuantityDifference),

            "valuedifference" => request.Descending
                ? query.OrderByDescending(
                    x => x.ValueDifference)
                : query.OrderBy(
                    x => x.ValueDifference),

            _ => request.Descending
                ? query.OrderByDescending(
                    x => x.Item!.ItemCode)
                : query.OrderBy(
                    x => x.Item!.ItemCode)
        };
    }
}
