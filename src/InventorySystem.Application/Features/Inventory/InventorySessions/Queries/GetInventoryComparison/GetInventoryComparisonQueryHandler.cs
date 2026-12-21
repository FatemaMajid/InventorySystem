using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using InventorySystem.Application.Common.Interfaces;
using MediatR;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;

public class GetInventoryComparisonQueryHandler
    : IRequestHandler<GetInventoryComparisonQuery, GetInventoryComparisonResponse>
{
    private readonly IApplicationDbContext _context;
    private readonly InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog.ICatalogContext _catalog;

    public GetInventoryComparisonQueryHandler(
        IApplicationDbContext context, InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog.ICatalogContext catalog)
    {
        _context = context;
        _catalog = catalog;
    }

    public async Task<GetInventoryComparisonResponse> Handle(
        GetInventoryComparisonQuery request,
        CancellationToken cancellationToken)
    {
        var scope = request.Scope;
        var sessions = scope == null ? Array.Empty<Domain.Entities.InventorySession>() : (await GetConsolidatedDashboardQueryHandler.SelectSessionsAsync(_context,scope,cancellationToken)).Sessions;
        var sessionIds = scope == null ? new[] { request.SessionId } : sessions.Select(x => x.Id).ToArray();
        var query = _context.InventoryDetails
            .AsNoTracking()
            .Where(x =>
                sessionIds.Contains(x.InventorySessionId) &&
                !x.InventorySession!.IsDeleted &&
                !x.Item!.IsDeleted);

        var scopeDataStates = await InventoryDataState.ForScopeAsync(sessions, query, cancellationToken);

        var availableUnits = await query
            .Where(x => x.Item!.UnitId.HasValue)
            .Select(x => new InventoryComparisonUnit
            {
                UnitId = x.Item!.UnitId!.Value,
                UnitNameArabic = x.Item.Unit!.UnitNameArabic,
                UnitNameEnglish = x.Item.Unit.UnitNameEnglish
            })
            .Distinct()
            .OrderBy(x => x.UnitNameArabic)
            .ToListAsync(cancellationToken);

        var hasItemsWithoutUnit = await query
            .AnyAsync(x => !x.Item!.UnitId.HasValue, cancellationToken);

        query = MerchandiseTypeFilter.Apply(query, request.MerchandiseType);
        query = await CatalogSelectionFilter.ApplyAsync(query, request.CatalogSelection, _catalog, cancellationToken);

        // Pair view supports paginated UI requests and unpaginated exports.
        if (request.PairView && string.Equals(request.Status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase))
        {
            var matchingQuery = await ClassificationReviewFilter.ApplyAsync(
                ApplyFilters(query, request), request.ReviewOnly, cancellationToken);
            var matchingIds = (await matchingQuery.Select(x => x.Id)
                .ToListAsync(cancellationToken)).ToHashSet();
            var seasonalIds = MerchandiseTypeFilter.IsActive(request.MerchandiseType)
                ? (await query.Select(x => x.Id).ToListAsync(cancellationToken)).ToHashSet()
                : null;
            var pairs = new List<PotentialMatchPair>();
            var handler = new GetPotentialMatchesQueryHandler(_context);
            var locations = sessions.ToDictionary(x => x.Id);
            foreach (var id in sessionIds.OrderBy(x => x))
            {
                foreach (var pair in await handler.GetAllAsync(id, cancellationToken))
                {
                    if (seasonalIds != null && (!seasonalIds.Contains(pair.SurplusDetailId) || !seasonalIds.Contains(pair.DeficitDetailId))) continue;
                    if (!matchingIds.Contains(pair.SurplusDetailId) && !matchingIds.Contains(pair.DeficitDetailId)) continue;
                    if (locations.TryGetValue(id, out var session))
                    {
                        pair.BranchName = request.Language == "en" ? session.Branch?.BranchNameEnglish ?? session.Branch?.BranchNameArabic : session.Branch?.BranchNameArabic;
                        pair.StoreName = request.Language == "en" ? session.Store?.StoreNameEnglish ?? session.Store?.StoreNameArabic : session.Store?.StoreNameArabic;
                    }
                    pairs.Add(pair);
                }
            }
            // Preserve existing filtered item totals; partners shown for context do not bypass the search.
            var pairIds = pairs.SelectMany(x => new[] { x.SurplusDetailId, x.DeficitDetailId }).Distinct().ToArray();
            var pairRows = pairIds.Length == 0 ? new List<GetConsolidatedDashboardQueryHandler.Row>() : await matchingQuery.Where(x => EF.Constant(pairIds).Contains(x.Id)).Select(x => new GetConsolidatedDashboardQueryHandler.Row(x.Id,x.InventorySessionId,x.ItemId,x.QuantityBefore,x.QuantityAfter,x.ConsumerPriceBefore,x.ConsumerPriceAfter,x.BeforeValue,x.AfterValue,x.Item!.UnitId)).ToListAsync(cancellationToken);
            var orderedPairs = request.SortBy.Equals("Difference", StringComparison.OrdinalIgnoreCase)
                ? (request.Descending ? pairs.OrderByDescending(x => x.QuantityGap) : pairs.OrderBy(x => x.QuantityGap)).ThenBy(x => x.SurplusDetailId).ThenBy(x => x.DeficitDetailId).ToList()
                : pairs;
            var pairPage = Math.Max(request.PageNumber, 1);
            var pairSize = request.PageSize <= 0 ? 0 : Math.Clamp(request.PageSize, 1, 300);
            return new GetInventoryComparisonResponse
            {
                ScopeSessionCount = sessions.Length,
                ScopeDataStates = scopeDataStates,
                Pairs = pairSize == 0 ? orderedPairs.ToArray() : orderedPairs.Skip((int)Math.Min(((long)pairPage - 1) * pairSize, orderedPairs.Count)).Take(pairSize).ToArray(),
                FilteredTotals = GetConsolidatedDashboardQueryHandler.Totals(pairRows),
                AvailableUnits = availableUnits,
                HasItemsWithoutUnit = hasItemsWithoutUnit,
                TotalCount = orderedPairs.Count,
                PageNumber = pairPage,
                PageSize = pairSize
            };
        }

        if (MerchandiseTypeFilter.IsActive(request.MerchandiseType) &&
            string.Equals(request.Status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase))
        {
            var seasonalIds = (await query.Select(x => x.Id).ToListAsync(cancellationToken)).ToHashSet();
            var matchedIds = new HashSet<int>();
            var handler = new GetPotentialMatchesQueryHandler(_context);
            foreach (var id in sessionIds)
            {
                foreach (var pair in await handler.GetAllAsync(id, cancellationToken))
                {
                    if (!seasonalIds.Contains(pair.SurplusDetailId) || !seasonalIds.Contains(pair.DeficitDetailId))
                        continue;
                    matchedIds.Add(pair.SurplusDetailId);
                    matchedIds.Add(pair.DeficitDetailId);
                }
            }
            var ids = matchedIds.ToArray();
            query = ids.Length == 0 ? query.Where(x => false) : query.Where(x => EF.Constant(ids).Contains(x.Id));
        }
        else
        {
            query = await InventoryIndicators.FilterAsync(_context, query, sessionIds, request.Status, cancellationToken);
        }
        query = ApplyFilters(query, request);
        query = await ClassificationReviewFilter.ApplyAsync(
            query, request.ReviewOnly, cancellationToken);

        var totalCount =
            await query.CountAsync(cancellationToken);

        var filteredRows = await query.Select(x => new GetConsolidatedDashboardQueryHandler.Row(x.Id,x.InventorySessionId,x.ItemId,x.QuantityBefore,x.QuantityAfter,x.ConsumerPriceBefore,x.ConsumerPriceAfter,x.BeforeValue,x.AfterValue,x.Item!.UnitId)).ToListAsync(cancellationToken);
        var filteredTotals = GetConsolidatedDashboardQueryHandler.Totals(filteredRows);
        query = ApplySorting(query, request);

        var pageNumber = Math.Max(request.PageNumber, 1);
        var pageSize = request.PageSize <= 0
            ? 0
            : Math.Clamp(request.PageSize, 1, 300);

        if (pageSize > 0)
        {
            query = query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize);
        }

        var items = await query
    .Select(x => new InventoryComparisonItem
    {
        InventoryDetailId = x.Id,
        InventoryType = (int)x.InventorySession!.InventoryType,
        ItemId = x.ItemId,
        BranchName = x.InventorySession!.Branch!.BranchNameArabic,
        BranchNameEnglish = x.InventorySession.Branch.BranchNameEnglish,
        StoreName = x.InventorySession.Store!.StoreNameArabic,
        StoreNameEnglish = x.InventorySession.Store.StoreNameEnglish,
        ItemCode = x.Item!.ItemCode,
        ItemName1 = x.Item.ItemName1,
        ItemName2 = x.Item.ItemName2,
        CategoryId = x.Item.CategoryId,
        ReviewCategoryArabic = x.Item.Category != null ? x.Item.Category.CategoryNameArabic : null,
        ReviewCategoryEnglish = x.Item.Category != null ? x.Item.Category.CategoryNameEnglish : null,
        CategoryName = x.Item.Category != null
            ? (request.Language == "en" ? x.Item.Category.CategoryNameEnglish ?? x.Item.Category.CategoryNameArabic : x.Item.Category.CategoryNameArabic)
            : string.Empty,
        UnitId = x.Item.UnitId,
        UnitName = x.Item.Unit != null
            ? (request.Language == "en" ? x.Item.Unit.UnitNameEnglish ?? x.Item.Unit.UnitNameArabic : x.Item.Unit.UnitNameArabic)
            : string.Empty,
        QuantityBefore = x.QuantityBefore,
        QuantityAfter = x.QuantityAfter,
        QuantityDifference = x.QuantityDifference,
        DifferencePercentage =
            x.QuantityBefore.HasValue &&
            x.QuantityBefore.Value != 0 &&
            x.QuantityDifference.HasValue
                ? x.QuantityDifference.Value /
                  x.QuantityBefore.Value * 100
                : null,
        ConsumerPriceBefore = x.ConsumerPriceBefore,
        ConsumerPriceAfter = x.ConsumerPriceAfter,
        BeforeValue = x.BeforeValue,
        AfterValue = x.AfterValue,
        ValueDifference = x.ValueDifference,
        UnitNotDefined = !x.Item!.UnitId.HasValue,
        Status = x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m)) ? "FullyDepleted" : x.Status,
        Description = x.Description
    })
    .ToListAsync(cancellationToken);

        return new GetInventoryComparisonResponse
        {
            ScopeSessionCount = sessions.Length,
                ScopeDataStates = scopeDataStates,
            FilteredTotals = filteredTotals,
            Items = items,
            AvailableUnits = availableUnits,
            HasItemsWithoutUnit = hasItemsWithoutUnit,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    private static IQueryable<Domain.Entities.InventoryDetail> ApplyFilters(
    IQueryable<Domain.Entities.InventoryDetail> query,
    GetInventoryComparisonQuery request)
    {
        var itemCode = request.ItemCode?.Trim();
        var itemName = request.ItemName?.Trim();

        if (!string.IsNullOrWhiteSpace(itemCode) &&
            !string.IsNullOrWhiteSpace(itemName) &&
            string.Equals(itemCode, itemName, StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(x =>
                x.Item!.ItemCode.Contains(itemCode) ||
                x.Item.ItemName1.Contains(itemName) ||
                x.Item.ItemName2.Contains(itemName));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(itemCode))
            {
                query = query.Where(x =>
                    x.Item!.ItemCode.Contains(itemCode));
            }

            if (!string.IsNullOrWhiteSpace(itemName))
            {
                query = query.Where(x =>
                    x.Item!.ItemName1.Contains(itemName) ||
                    x.Item.ItemName2.Contains(itemName));
            }
        }

        if (request.CategoryId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.CategoryId == request.CategoryId.Value);
        }

        if (request.WithoutUnit)
        {
            query = query.Where(x => !x.Item!.UnitId.HasValue);
        }
        else if (request.UnitId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.UnitId == request.UnitId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && !InventoryIndicators.IsIndicator(request.Status))
        {
            var status = request.Status.Trim();

            if (string.Equals(status, "PriceChanged", StringComparison.OrdinalIgnoreCase)) {
                query = query.Where(x => x.ConsumerPriceBefore.HasValue && x.ConsumerPriceAfter.HasValue && Math.Abs(x.ConsumerPriceBefore.Value - x.ConsumerPriceAfter.Value) >= 500m);
            } else if (string.Equals(status, "FullyDepleted", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "BeforeOnly", StringComparison.OrdinalIgnoreCase)) {
                query = query.Where(x => x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m)));
            } else if (status is "Increase" or "Decrease" or "NoDifference") {
                query = query.Where(x => x.Status == status && !(x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m))));
            } else {
                query = query.Where(x => x.Status == status);
            }
        }

        return query;
    }

    private static IQueryable<Domain.Entities.InventoryDetail> ApplySorting(
        IQueryable<Domain.Entities.InventoryDetail> query,
        GetInventoryComparisonQuery request)
    {
        var sortBy = request.SortBy
            .Trim()
            .ToLowerInvariant();

        if (sortBy == "differencemagnitude")
            return query.OrderByDescending(x => x.QuantityDifference < 0 ? -x.QuantityDifference : x.QuantityDifference)
                .ThenBy(x => x.Item!.ItemCode);

        return sortBy switch
        {
            "decreasemagnitude" => request.Descending
                ? query.OrderByDescending(x => Math.Abs((x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m))).ThenBy(x => x.Id)
                : query.OrderBy(x => Math.Abs((x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m))).ThenBy(x => x.Id),

            "pricechangemagnitude" => request.Descending
                ? query.OrderByDescending(x => Math.Abs((x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m))).ThenBy(x => x.Id)
                : query.OrderBy(x => Math.Abs((x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m))).ThenBy(x => x.Id),

            "afterquantity" => request.Descending
                ? query.OrderByDescending(x => (x.QuantityAfter ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityAfter ?? 0m)).ThenBy(x => x.Id),

            "beforequantity" => request.Descending
                ? query.OrderByDescending(x => (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id),

            "itemname" => request.Descending
                ? query.OrderByDescending(x => x.Item!.ItemName1)
                : query.OrderBy(x => x.Item!.ItemName1),

            "quantitybefore" => request.Descending
                ? query.OrderByDescending(x => x.QuantityBefore)
                : query.OrderBy(x => x.QuantityBefore),

            "quantityafter" => request.Descending
                ? query.OrderByDescending(x => x.QuantityAfter)
                : query.OrderBy(x => x.QuantityAfter),

            "difference" => request.Descending
                ? query.OrderByDescending(x => (x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id),

            "consumerpricebefore" => request.Descending
                ? query.OrderByDescending(x => x.ConsumerPriceBefore).ThenBy(x => x.Id)
                : query.OrderBy(x => x.ConsumerPriceBefore).ThenBy(x => x.Id),
            "consumerpriceafter" => request.Descending
                ? query.OrderByDescending(x => x.ConsumerPriceAfter).ThenBy(x => x.Id)
                : query.OrderBy(x => x.ConsumerPriceAfter).ThenBy(x => x.Id),
            "consumerpricedifference" => request.Descending
                ? query.OrderByDescending(x => (x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m)).ThenBy(x => x.Id),
            "differencepercentage" => request.Descending
                ? query.OrderByDescending(x => x.QuantityBefore.HasValue && x.QuantityBefore != 0m ? ((x.QuantityAfter ?? 0m) - x.QuantityBefore.Value) * 100m / x.QuantityBefore.Value : 0m).ThenBy(x => x.Id)
                : query.OrderBy(x => x.QuantityBefore.HasValue && x.QuantityBefore != 0m ? ((x.QuantityAfter ?? 0m) - x.QuantityBefore.Value) * 100m / x.QuantityBefore.Value : 0m).ThenBy(x => x.Id),

            "beforevalue" => request.Descending
                ? query.OrderByDescending(x => x.BeforeValue)
                : query.OrderBy(x => x.BeforeValue),

            "aftervalue" => request.Descending
                ? query.OrderByDescending(x => x.AfterValue)
                : query.OrderBy(x => x.AfterValue),

            "valuedifference" => request.Descending
                ? query.OrderByDescending(x => x.ValueDifference)
                : query.OrderBy(x => x.ValueDifference),

            "status" => request.Descending
                ? query.OrderByDescending(x => x.Status)
                : query.OrderBy(x => x.Status),

            _ => request.Descending
                ? query.OrderByDescending(x => x.Item!.ItemCode).ThenBy(x => x.Id)
                : query.OrderBy(x => x.Item!.ItemCode).ThenBy(x => x.Id)
        };
    }
}
