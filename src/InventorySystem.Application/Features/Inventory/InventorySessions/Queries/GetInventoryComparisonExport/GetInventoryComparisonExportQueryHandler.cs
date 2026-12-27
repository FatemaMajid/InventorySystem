using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparisonExport;

public class GetInventoryComparisonExportQueryHandler
    : IRequestHandler<
        GetInventoryComparisonExportQuery,
        IReadOnlyList<InventoryComparisonExportItem>>
{
    private readonly IApplicationDbContext _context;
    private readonly InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog.ICatalogContext _catalog;

    public GetInventoryComparisonExportQueryHandler(
        IApplicationDbContext context, InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog.ICatalogContext catalog)
    {
        _context = context;
        _catalog = catalog;
    }

    public async Task<IReadOnlyList<InventoryComparisonExportItem>> Handle(
        GetInventoryComparisonExportQuery request,
        CancellationToken cancellationToken)
    {
        var query = _context.InventoryDetails
            .AsNoTracking()
            .Where(x =>
                x.InventorySessionId == request.SessionId &&
                !x.InventorySession!.IsDeleted &&
                !x.Item!.IsDeleted);

        query = MerchandiseTypeFilter.Apply(query, request.MerchandiseType);
        query = await CatalogSelectionFilter.ApplyAsync(query, request.CatalogSelection, _catalog, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.ItemCode) && string.Equals(request.ItemCode.Trim(), request.ItemName?.Trim(), StringComparison.OrdinalIgnoreCase)){
            var value = request.ItemCode.Trim();
            query = query.Where(x => x.Item!.ItemCode.Contains(value) || x.Item.ItemName1.Contains(value) || x.Item.ItemName2.Contains(value));
        } else {
        if (!string.IsNullOrWhiteSpace(request.ItemCode))
        {
            var value = request.ItemCode.Trim();

            query = query.Where(x =>
                x.Item!.ItemCode.Contains(value));
        }

        if (!string.IsNullOrWhiteSpace(request.ItemName))
        {
            var value = request.ItemName.Trim();

            query = query.Where(x =>
                x.Item!.ItemName1.Contains(value) ||
                x.Item.ItemName2.Contains(value));
        }

        }
        if (request.CategoryId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.CategoryId == request.CategoryId.Value);
        }

        if (request.WithoutUnit) {
            query = query.Where(x => !x.Item!.UnitId.HasValue);
        } else if (request.UnitId.HasValue)
        {
            query = query.Where(x =>
                x.Item!.UnitId == request.UnitId.Value);
        }

        query = await InventoryIndicators.FilterAsync(_context, query, new[] { request.SessionId }, request.Status, cancellationToken);
        if (!string.IsNullOrWhiteSpace(request.Status) && !InventoryIndicators.IsIndicator(request.Status))
        {
            var value = request.Status.Trim();

            if (string.Equals(value, "PriceChanged", StringComparison.OrdinalIgnoreCase)) {
                query = query.Where(x => x.ConsumerPriceBefore.HasValue && x.ConsumerPriceAfter.HasValue && Math.Abs(x.ConsumerPriceBefore.Value - x.ConsumerPriceAfter.Value) >= 500m);
            } else if (string.Equals(value, "FullyDepleted", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "BeforeOnly", StringComparison.OrdinalIgnoreCase)) {
                query = query.Where(x => x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m)));
            } else if (value is "Increase" or "Decrease" or "NoDifference") {
                query = query.Where(x => x.Status == value && !(x.QuantityBefore.HasValue && (!x.QuantityAfter.HasValue || (x.QuantityBefore != 0m && x.QuantityAfter == 0m))));
            } else {
                query = query.Where(x => x.Status == value);
            }
        }

        query = await ClassificationReviewFilter.ApplyAsync(
            query, request.ReviewOnly, cancellationToken);

        query = ApplySorting(
            query,
            request.SortBy,
            request.Descending);



        return await query
            .Select(x => new InventoryComparisonExportItem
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
                    ? (request.Language == "en" ? x.Item.Category.CategoryNameEnglish : x.Item.Category.CategoryNameArabic) ?? string.Empty
                    : string.Empty,
                UnitId = x.Item.UnitId,
                UnitName = x.Item.Unit != null
                    ? (request.Language == "en" ? x.Item.Unit.UnitNameEnglish : x.Item.Unit.UnitNameArabic) ?? string.Empty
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
    }

    private static IQueryable<Domain.Entities.InventoryDetail> ApplySorting(
        IQueryable<Domain.Entities.InventoryDetail> query,
        string sortBy,
        bool descending)
    {
        if (sortBy.Equals("DifferenceMagnitude", StringComparison.OrdinalIgnoreCase))
            return query.OrderByDescending(x => x.QuantityDifference < 0 ? -x.QuantityDifference : x.QuantityDifference).ThenBy(x => x.Item!.ItemCode);
        return sortBy.Trim().ToLowerInvariant() switch
        {
            "decreasemagnitude" => descending
                ? query.OrderByDescending(x => Math.Abs((x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m))).ThenBy(x => x.Id)
                : query.OrderBy(x => Math.Abs((x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m))).ThenBy(x => x.Id),

            "pricechangemagnitude" => descending
                ? query.OrderByDescending(x => Math.Abs((x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m))).ThenBy(x => x.Id)
                : query.OrderBy(x => Math.Abs((x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m))).ThenBy(x => x.Id),

            "afterquantity" => descending
                ? query.OrderByDescending(x => (x.QuantityAfter ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityAfter ?? 0m)).ThenBy(x => x.Id),

            "beforequantity" => descending
                ? query.OrderByDescending(x => (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id),

            "itemname" => descending
                ? query.OrderByDescending(x => x.Item!.ItemName1)
                : query.OrderBy(x => x.Item!.ItemName1),

            "quantitybefore" => descending
                ? query.OrderByDescending(x => x.QuantityBefore)
                : query.OrderBy(x => x.QuantityBefore),

            "quantityafter" => descending
                ? query.OrderByDescending(x => x.QuantityAfter)
                : query.OrderBy(x => x.QuantityAfter),

            "difference" => descending
                ? query.OrderByDescending(x => (x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.QuantityAfter ?? 0m) - (x.QuantityBefore ?? 0m)).ThenBy(x => x.Id),

            "consumerpricebefore" => descending
                ? query.OrderByDescending(x => x.ConsumerPriceBefore).ThenBy(x => x.Id)
                : query.OrderBy(x => x.ConsumerPriceBefore).ThenBy(x => x.Id),
            "consumerpriceafter" => descending
                ? query.OrderByDescending(x => x.ConsumerPriceAfter).ThenBy(x => x.Id)
                : query.OrderBy(x => x.ConsumerPriceAfter).ThenBy(x => x.Id),
            "consumerpricedifference" => descending
                ? query.OrderByDescending(x => (x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m)).ThenBy(x => x.Id)
                : query.OrderBy(x => (x.ConsumerPriceAfter ?? 0m) - (x.ConsumerPriceBefore ?? 0m)).ThenBy(x => x.Id),
            "differencepercentage" => descending
                ? query.OrderByDescending(x => x.QuantityBefore.HasValue && x.QuantityBefore != 0m ? ((x.QuantityAfter ?? 0m) - x.QuantityBefore.Value) * 100m / x.QuantityBefore.Value : 0m).ThenBy(x => x.Id)
                : query.OrderBy(x => x.QuantityBefore.HasValue && x.QuantityBefore != 0m ? ((x.QuantityAfter ?? 0m) - x.QuantityBefore.Value) * 100m / x.QuantityBefore.Value : 0m).ThenBy(x => x.Id),

            "beforevalue" => descending
                ? query.OrderByDescending(x => x.BeforeValue)
                : query.OrderBy(x => x.BeforeValue),

            "aftervalue" => descending
                ? query.OrderByDescending(x => x.AfterValue)
                : query.OrderBy(x => x.AfterValue),

            "valuedifference" => descending
                ? query.OrderByDescending(x => x.ValueDifference)
                : query.OrderBy(x => x.ValueDifference),

            "status" => descending
                ? query.OrderByDescending(x => x.Status)
                : query.OrderBy(x => x.Status),

            _ => descending
                ? query.OrderByDescending(x => x.Item!.ItemCode)
                : query.OrderBy(x => x.Item!.ItemCode)
        };
    }
}

public class InventoryComparisonExportItem
{
    public int InventoryDetailId { get; init; }
    public int ItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName1 { get; init; } = string.Empty;
    public string? ItemName2 { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ReviewCategoryArabic { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? ReviewCategoryEnglish { get; init; }

    public string? MerchandiseReviewReason =>
        MerchandiseClassificationReview.GetReason(
            ItemCode, ItemName1, ItemName2,
            ReviewCategoryArabic, ReviewCategoryEnglish);
    public int? CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public int? UnitId { get; init; }
    public string UnitName { get; init; } = string.Empty;
    public decimal? QuantityBefore { get; init; }
    public decimal? QuantityAfter { get; init; }
    public decimal? QuantityDifference { get; init; }
    public decimal? ConsumerPriceBefore { get; init; }
    public decimal? ConsumerPriceAfter { get; init; }
    public decimal? BeforeValue { get; init; }
    public decimal? AfterValue { get; init; }
    public decimal? ValueDifference { get; init; }
    public decimal? DifferencePercentage { get; init; }
    public bool UnitNotDefined { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Description { get; init; }
}
