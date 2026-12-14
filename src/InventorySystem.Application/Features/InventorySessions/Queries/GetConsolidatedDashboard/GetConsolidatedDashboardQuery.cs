using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Domain.Entities;
using InventorySystem.Domain.Enums;
using MediatR;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;

public record GetConsolidatedDashboardQuery(int Year, InventoryType InventoryType, int? BranchId, int? StoreId, string? StoreType, int? Half, int[]? BranchIds = null, bool IncludeOverview = false, int[]? StoreIds = null, bool CombineTypes = false) : IRequest<object> {
    public int[] SelectedBranchIds => BranchIds is { Length: > 0 } ? BranchIds : BranchId.HasValue ? new[] { BranchId.Value } : Array.Empty<int>();
    public int[] SelectedStoreIds => StoreIds is { Length: > 0 } ? StoreIds : StoreId.HasValue ? new[] { StoreId.Value } : Array.Empty<int>();
    public bool IsSingleBranch => SelectedBranchIds.Length == 1;
}

public class GetConsolidatedDashboardQueryHandler(IApplicationDbContext context) : IRequestHandler<GetConsolidatedDashboardQuery, object>{
    internal static string TypeOf(Store store){
        var ar = store.StoreNameArabic;
        var en = store.StoreNameEnglish ?? "";
        if (store.StoreCode == "0" || ar.Contains("جميع المستودعات") || en.Equals("All Stores", StringComparison.OrdinalIgnoreCase)) return "all";
        if (ar.Contains("المعرض") || en.Contains("Exhibition", StringComparison.OrdinalIgnoreCase)) return "showroom";
        if (ar.Contains("الشتوي") || en.Contains("Winter", StringComparison.OrdinalIgnoreCase)) return "winter";
        if (ar.Contains("الصيفي") || en.Contains("Summer", StringComparison.OrdinalIgnoreCase)) return "summer";
        if (ar.Contains("المدرسي") || en.Contains("School", StringComparison.OrdinalIgnoreCase)) return "school";
        if (ar.Contains("المفروشات") || en.Contains("Furniture", StringComparison.OrdinalIgnoreCase)) return "furniture";
        if (ar.Contains("المخزن") || en.Contains("Main Store", StringComparison.OrdinalIgnoreCase)) return "main";
        return "other";
    }
    internal sealed record Row(int DetailId, int SessionId, int ItemId, decimal? Before, decimal? After, decimal? PriceBefore, decimal? PriceAfter, decimal? ValueBefore, decimal? ValueAfter, int? UnitId, string ItemCode = ""){
        public decimal Delta => (After ?? 0m) - (Before ?? 0m);
    }
    internal static object Totals(IEnumerable<Row> source){
        var rows = source.ToArray();
        var qb = rows.Sum(x => x.Before ?? 0m);
        var qa = rows.Sum(x => x.After ?? 0m);
        var vb = rows.Sum(x => x.ValueBefore ?? 0m);
        var va = rows.Sum(x => x.ValueAfter ?? 0m);
        return new { count = rows.Length, matchedItemCount = rows.Count(x=>x.Before.HasValue && x.After.HasValue && x.Delta==0), increasedItemCount = rows.Count(x => x.Delta > 0m), decreasedItemCount = rows.Count(x => x.Delta < 0m), increasedPriceItemCount = rows.Count(x => x.PriceBefore.HasValue && x.PriceAfter.HasValue && x.PriceAfter.Value-x.PriceBefore.Value >= 500m), decreasedPriceItemCount = rows.Count(x => x.PriceBefore.HasValue && x.PriceAfter.HasValue && x.PriceBefore.Value-x.PriceAfter.Value >= 500m), quantityBefore = qb, quantityAfter = qa, quantityDifference = qa-qb, quantityIncrease = rows.Sum(x => Math.Max(0m,x.Delta)), quantityDecrease = rows.Sum(x => Math.Max(0m,-x.Delta)), valueBefore = vb, valueAfter = va, valueDifference = va-vb, valueIncrease = rows.Sum(x => Math.Max(0m,(x.ValueAfter ?? 0m)-(x.ValueBefore ?? 0m))), valueDecrease = rows.Sum(x => Math.Max(0m,(x.ValueBefore ?? 0m)-(x.ValueAfter ?? 0m))), differencePercentage = vb == 0 ? (decimal?)null : (va-vb)/vb*100m, priceSumBefore = rows.Sum(x => x.PriceBefore ?? 0m), priceSumAfter = rows.Sum(x => x.PriceAfter ?? 0m), missingValueBefore = rows.Count(x => x.Before.HasValue && !x.ValueBefore.HasValue), missingValueAfter = rows.Count(x => x.After.HasValue && !x.ValueAfter.HasValue), units = rows.GroupBy(x => x.UnitId).Select(g => new { unitId = g.Key, quantityBefore = g.Sum(x => x.Before ?? 0m), quantityAfter = g.Sum(x => x.After ?? 0m), quantityIncrease = g.Sum(x => Math.Max(0m,x.Delta)), quantityDecrease = g.Sum(x => Math.Max(0m,-x.Delta)) }).ToArray() };
    }
    internal static AttentionSummary AttentionFromRows(IReadOnlyList<Row> rows, HashSet<int> matched, long pairCount) {
        bool Newly(Row x) => !x.Before.HasValue && x.After.HasValue;
        bool Depleted(Row x) => x.Before.HasValue && (!x.After.HasValue || (x.Before != 0m && x.After == 0m));
        bool Price(Row x) => x.PriceBefore.HasValue && x.PriceAfter.HasValue && Math.Abs(x.PriceBefore.Value-x.PriceAfter.Value) >= 500m;
        bool Doubled(Row x) => InventoryIndicators.IsDoubled(x.Before,x.After);
        return new AttentionSummary {
            Total = rows.Count(x => Newly(x) || Depleted(x) || Price(x) || !x.UnitId.HasValue || Doubled(x) || matched.Contains(x.DetailId)),
            NewlyCounted = rows.Count(Newly), FullyDepleted = rows.Count(Depleted), PriceChanged = rows.Count(Price),
            UnitNotDefined = rows.Count(x => !x.UnitId.HasValue), Doubled = rows.Count(Doubled),
            Offsetting = rows.Count(x => matched.Contains(x.DetailId)), OffsettingPairCount = pairCount
        };
    }
    internal static async Task<(object Categories,long PairCount,AttentionSummary Attention,HashSet<int> Matched)> CategoriesAsync(IApplicationDbContext context, IReadOnlyList<Row> rows, IEnumerable<int> sessionIds, CancellationToken ct){
        var (matched,pairCount) = await InventoryIndicators.OffsettingAsync(context,sessionIds,ct);
        return (new {
            increase = Totals(rows.Where(x => x.Before.HasValue && x.After.HasValue && x.Delta > 0 && !(x.Before.HasValue && (!x.After.HasValue || (x.Before != 0m && x.After == 0m))))),
            decrease = Totals(rows.Where(x => x.Before.HasValue && x.After.HasValue && x.Delta < 0 && !(x.Before.HasValue && (!x.After.HasValue || (x.Before != 0m && x.After == 0m))))),
            match = Totals(rows.Where(x => x.Before.HasValue && x.After.HasValue && x.Delta == 0)),
            newlyCounted = Totals(rows.Where(x => !x.Before.HasValue && x.After.HasValue)),
            fullyDepleted = Totals(rows.Where(x => x.Before.HasValue && (!x.After.HasValue || (x.Before != 0m && x.After == 0m)))),
            priceChanged = Totals(rows.Where(x => x.PriceBefore.HasValue && x.PriceAfter.HasValue && Math.Abs(x.PriceAfter.Value-x.PriceBefore.Value) >= 500m)),
            unitNotDefined = Totals(rows.Where(x => !x.UnitId.HasValue)),
            offsetting = Totals(rows.Where(x => matched.Contains(x.DetailId))),
            doubled = Totals(rows.Where(x => InventoryIndicators.IsDoubled(x.Before,x.After)))
        },pairCount,AttentionFromRows(rows,matched,pairCount),matched);
    }
    internal static object[] AuditExamples(IEnumerable<Row> source, InventorySession[] sessions, HashSet<int> matched){
        var rows=source.ToArray();var map=sessions.ToDictionary(x=>x.Id);
        var groups=new (string Code,Func<Row,bool> Filter)[]{("financial",x=>true),("doubled",x=>InventoryIndicators.IsDoubled(x.Before,x.After)),("depleted",x=>x.Before.HasValue&&(!x.After.HasValue||(x.Before!=0m&&x.After==0m))),("offsetting",x=>matched.Contains(x.DetailId))};
        return groups.SelectMany(g=>rows.Where(x=>g.Filter(x)&&Math.Abs((x.ValueAfter??0m)-(x.ValueBefore??0m))>0m).OrderByDescending(x=>Math.Abs((x.ValueAfter??0m)-(x.ValueBefore??0m))).ThenBy(x=>x.DetailId).Take(3).Select(x=>{
            var location=map[x.SessionId];return (object)new {indicator=g.Code,itemCode=x.ItemCode,valueDifference=(x.ValueAfter??0m)-(x.ValueBefore??0m),branchName=location.Branch?.BranchNameArabic,branchNameEnglish=location.Branch?.BranchNameEnglish,storeName=location.Store?.StoreNameArabic,storeNameEnglish=location.Store?.StoreNameEnglish,inventoryType=location.InventoryType.ToString()};
        })).ToArray();
    }
    internal static object[] DoubledDistribution(IEnumerable<Row> source,InventorySession[] sessions){
        var map=sessions.ToDictionary(x=>x.Id);
        return source.Where(x=>InventoryIndicators.IsDoubled(x.Before,x.After)).GroupBy(x=>map[x.SessionId].Store is Store store?TypeOf(store):"other").Select(g=>(object)new {storeType=g.Key,count=g.Count()}).ToArray();
    }
    internal static async Task<(InventorySession[] Sessions,int CandidateCount)> SelectSessionsAsync(IApplicationDbContext context,GetConsolidatedDashboardQuery request,CancellationToken ct){
        var start = new DateTime(request.Year, 1, 1);
        var end = start.AddYears(1);
        var stores = await context.Stores.AsNoTracking().Where(x => !x.IsDeleted).ToListAsync(ct);
        var selectedStores = request.SelectedStoreIds;
        var selectedTypes = (request.StoreType ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var eligible = stores.Where(x => TypeOf(x) != "all" && (selectedStores.Length == 0 || selectedStores.Contains(x.Id)) && (selectedTypes.Length == 0 || selectedTypes.Contains(TypeOf(x)))).Select(x => x.Id).ToArray();
        var query = context.InventorySessions.AsNoTracking().Where(x => !x.IsDeleted && x.Status == "Completed" && (request.CombineTypes ? (x.InventoryType == InventoryType.Annual || x.InventoryType == InventoryType.SemiAnnual) : x.InventoryType == request.InventoryType) && x.InventoryDate >= start && x.InventoryDate < end && eligible.Contains(x.StoreId));
        var branchIds = request.SelectedBranchIds;
        if (branchIds.Length > 0) query = query.Where(x => branchIds.Contains(x.BranchId));
        var candidates = await query.Include(x => x.Branch).Include(x => x.Store).ToListAsync(ct);
        var sessions = LatestSessions(candidates);
        return (sessions,candidates.Count);
    }
    // A location can contribute once PER inventory type, not once across both periods.
    public static InventorySession[] LatestSessions(IEnumerable<InventorySession> candidates) => candidates
        .GroupBy(x => new { x.BranchId, x.StoreId, x.InventoryType })
        .Select(g => g.OrderByDescending(x => x.InventoryDate).ThenByDescending(x => x.Id).First()).ToArray();
    public async Task<object> Handle(GetConsolidatedDashboardQuery request, CancellationToken ct){
        var (sessions,candidateCount) = await SelectSessionsAsync(context,request,ct);
        var ids = sessions.Select(x => x.Id).ToArray();
        var rows = await context.InventoryDetails.AsNoTracking().Where(x => ids.Contains(x.InventorySessionId) && !x.Item!.IsDeleted).Select(x => new Row(x.Id,x.InventorySessionId,x.ItemId,x.QuantityBefore,x.QuantityAfter,x.ConsumerPriceBefore,x.ConsumerPriceAfter,x.BeforeValue,x.AfterValue,x.Item!.UnitId,x.Item.ItemCode)).ToListAsync(ct);
        var categoryData = await CategoriesAsync(context,rows,ids,ct);
        var lookup = rows.ToLookup(x => x.SessionId);
        var top = request.IncludeOverview ? await context.InventoryDetails.AsNoTracking()
            .Where(x => ids.Contains(x.InventorySessionId) && !x.Item!.IsDeleted && x.ValueDifference.HasValue)
            .OrderByDescending(x => Math.Abs(x.ValueDifference!.Value)).ThenBy(x => x.Id).Take(10)
            .Select(x => new { x.InventorySessionId, x.Item!.ItemCode, itemName = x.Item.ItemName1, valueDifference = x.ValueDifference!.Value }).ToListAsync(ct) : null;
        var locations = sessions.ToDictionary(x => x.Id);
        var topValueDifferences = top?.Select(x => new { x.ItemCode, x.itemName, x.valueDifference, branchName = locations[x.InventorySessionId].Branch?.BranchNameArabic, branchNameEnglish = locations[x.InventorySessionId].Branch?.BranchNameEnglish, storeName = locations[x.InventorySessionId].Store?.StoreNameArabic, storeNameEnglish = locations[x.InventorySessionId].Store?.StoreNameEnglish }).ToArray();
        // Reuse the already calculated offsetting IDs. No additional per-location database queries.
        InventoryRecommendation[] Advice(IEnumerable<InventorySession> scope){
            var included=scope.ToArray(); var data=included.SelectMany(x=>lookup[x.Id]).ToArray();
            var a=AttentionFromRows(data,categoryData.Matched,0);
            var advice=InventoryRecommendations.Evaluate(new InventoryRecommendationMetrics(data.Length,
                data.Count(x=>x.Before.HasValue && x.After.HasValue && x.Delta==0),
                data.Sum(x=>x.ValueBefore??0m),data.Sum(x=>(x.ValueAfter??0m)-(x.ValueBefore??0m)),
                data.Sum(x=>Math.Max(0m,(x.ValueAfter??0m)-(x.ValueBefore??0m))),data.Sum(x=>Math.Max(0m,(x.ValueBefore??0m)-(x.ValueAfter??0m))),
                data.Sum(x=>Math.Max(0m,x.Delta)),data.Sum(x=>Math.Max(0m,-x.Delta)),
                a.PriceChanged,a.Doubled,a.Offsetting,a.UnitNotDefined,a.NewlyCounted,a.FullyDepleted,
                data.Count(x=>(x.Before.HasValue&&!x.ValueBefore.HasValue)||(x.After.HasValue&&!x.ValueAfter.HasValue)),
                included.Count(x=>!lookup[x.Id].Any(r=>r.Before.HasValue)||!lookup[x.Id].Any(r=>r.After.HasValue)))).ToList();
            bool byBranch=included.Select(x=>x.BranchId).Distinct().Count()>1;
            var focus=included.GroupBy(x=>byBranch?x.BranchId:x.StoreId).Select(g=>{
                var first=g.First();
                var gross=g.SelectMany(x=>lookup[x.Id]).Sum(x=>Math.Abs((x.ValueAfter??0m)-(x.ValueBefore??0m)));
                var ar=byBranch?first.Branch?.BranchNameArabic:first.Store?.StoreNameArabic;
                var en=byBranch?first.Branch?.BranchNameEnglish:first.Store?.StoreNameEnglish;
                return new { g.Key, Gross=gross, Ar=ar??g.Key.ToString(), En=en??ar??g.Key.ToString() };
            }).OrderByDescending(x=>x.Gross).ThenBy(x=>x.Key).ToArray();
            if(focus.Length>1 && focus[0].Gross>0m){
                var f=focus[0]; var value=f.Gross.ToString("#,0.###",System.Globalization.CultureInfo.InvariantCulture);
                advice.Add(new InventoryRecommendation("focusLocation","medium",$"أكبر إجمالي فروقات مالية مطلقة: {f.Ar} — {value} د.ع",$"Largest gross absolute financial variance: {f.En} — {value} IQD","ابدأ بمراجعة هذا الموقع من حيث الأثر المالي المطلق، مع مراعاة حجم مخزونه ونسبة الفروقات قبل تقييم الأداء.","Start with this location for absolute financial impact; consider inventory size and relative variance before judging performance."));
            }
            return advice.OrderBy(x=>x.Priority=="high"?0:x.Priority=="medium"?1:2).ToArray();
        }
        var typeTotals = request.CombineTypes ? new[]{InventoryType.Annual,InventoryType.SemiAnnual}.Select(type => {
            var selected = sessions.Where(x=>x.InventoryType==type).ToArray();
            return new { inventoryType=type.ToString(), sessionCount=selected.Length, totals=Totals(selected.SelectMany(x=>lookup[x.Id])) };
        }).ToArray() : null;
        var payload = new { request.Year, request.InventoryType, request.Half, auditExamples=AuditExamples(rows,sessions,categoryData.Matched), doubledDistribution=DoubledDistribution(rows,sessions), combinedTypes=request.CombineTypes, typeTotals, recommendations = Advice(sessions), sessionCount = sessions.Length, excludedOlderSessions = candidateCount-sessions.Length, totals = Totals(rows), categories = categoryData.Categories, attention = categoryData.Attention, topValueDifferences, offsettingPairCount = categoryData.PairCount, sessions = sessions.Select(x => new { x.Id, x.SessionNumber, x.BranchId, x.StoreId, x.InventoryDate, inventoryType=x.InventoryType.ToString(), combinedTypes=request.CombineTypes, branchName = x.Branch?.BranchNameArabic, branchNameEnglish = x.Branch?.BranchNameEnglish, storeName = x.Store?.StoreNameArabic, storeNameEnglish = x.Store?.StoreNameEnglish, storeType = x.Store == null ? "other" : TypeOf(x.Store), dataState = InventoryDataState.Classify(lookup[x.Id].Any(r => r.Before.HasValue),lookup[x.Id].Any(r => r.After.HasValue)), recommendations = Advice(new[]{x}), totals = Totals(lookup[x.Id]) }).ToArray(), branches = sessions.GroupBy(x => x.BranchId).Select(g => new { branchId = g.Key, branchName = g.First().Branch?.BranchNameArabic, branchNameEnglish = g.First().Branch?.BranchNameEnglish, recommendations = Advice(g), totals = Totals(g.SelectMany(x => lookup[x.Id])) }).ToArray() };
        var json=InventoryAnalysisReport.Json(payload);
        var result=System.Text.Json.JsonSerializer.Deserialize<Dictionary<string,object?>>(json.GetRawText())!;
        result["analysis"]=InventoryAnalysisReport.BuildBoth(json);
        return result;
    }
}
