using System.Globalization;
using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Common.Localization;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using Microsoft.EntityFrameworkCore;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService
{
    private async Task<(string Branch,string Store)> ScopeNames(GetConsolidatedDashboardQuery query,bool ar,CancellationToken ct){
        var branch = ar ? "جميع الفروع" : "All branches";
        var ids = query.SelectedBranchIds;
        if(ids.Length > 0){
            var selected = await _context.Branches.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id,ct);
            branch = string.Join(" / ",ids.Select(id => selected.TryGetValue(id,out var row) ? (ar ? row.BranchNameArabic : row.BranchNameEnglish ?? row.BranchNameArabic) : id.ToString(NumberCulture)));
        }
        var store = ar ? "جميع المستودعات" : "All stores";
        var storeIds = query.SelectedStoreIds;
        if(storeIds.Length > 0){
            var selected = await _context.Stores.AsNoTracking().Where(x => storeIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id,ct);
            store = string.Join(" / ",storeIds.Select(id => selected.TryGetValue(id,out var row) ? (ar ? row.StoreNameArabic : row.StoreNameEnglish ?? row.StoreNameArabic) : id.ToString(NumberCulture)));
        }
        return (branch,store);
    }
    private static string FilterLabel(string? status,bool ar) => status switch {
        "Increase" => ar ? "زيادة" : "Increase", "Decrease" => ar ? "نقص" : "Decrease", "NoDifference" => T("Match",ar),
        "AfterOnly" => T("NewlyCounted",ar), "BeforeOnly" => ar ? "أصناف ذات رصيد صفر بعد الجرد" : "Items with zero balance after inventory", "FullyDepleted" => T("FullyDepleted",ar), "PriceChanged" => T("PriceChanged",ar),
        "Offsetting" => T("PotentialMatches",ar), "Doubled" => T("Doubled",ar),
        null or "" or "All" => ar ? "جميع الحالات" : "All statuses", _ => status
    };
    private static string SafeNamePart(string part){
        var value = new string(part.Select(ch => char.IsControl(ch) || "<>:\"/\\|?*".Contains(ch) ? '-' : ch).ToArray()).Trim(' ','.','-');
        value = System.Text.RegularExpressions.Regex.Replace(value,@"\s+","_");
        return string.IsNullOrWhiteSpace(value) ? "NA" : value;
    }
    private static string ExportDate() => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).ToString("dd-MM-yyyy",CultureInfo.InvariantCulture);
    public async Task<string> DashboardFileNameAsync(int sessionId,string extension,string language,CancellationToken ct){
        var ar = Ar(language);
        var session = await _context.InventorySessions.AsNoTracking().Include(x => x.Branch).Include(x => x.Store).FirstAsync(x => x.Id == sessionId && !x.IsDeleted,ct);
        var branch = (ar ? session.Branch?.BranchNameArabic : session.Branch?.BranchNameEnglish) ?? session.Branch?.BranchNameArabic ?? session.BranchId.ToString(NumberCulture);
        var store = (ar ? session.Store?.StoreNameArabic : session.Store?.StoreNameEnglish) ?? session.Store?.StoreNameArabic ?? session.StoreId.ToString(NumberCulture);
        var parts = new[]{ar ? "تقرير_لوحة_الجرد" : "Inventory_Dashboard",branch,store,Label(session.InventoryType.ToString(),ar),session.InventoryDate.ToString("dd-MM-yyyy",CultureInfo.InvariantCulture),(ar ? "تصدير_" : "Export_")+ExportDate()};
        return string.Join("_",parts.Select(SafeNamePart)) + "." + extension;
    }
    public async Task<string> ConsolidatedFileNameAsync(GetConsolidatedDashboardQuery query,string format,string language,bool comparison,string? status,CancellationToken ct,GetInventoryComparisonQuery? filters = null){
        var ar = Ar(language);
        var names = await ScopeNames(query,ar,ct);
        var parts = new List<string>{comparison ? (format == "filtered-summary" ? FilteredComparisonPdf.SummaryTitle(ar) : (ar ? "تقرير_المقارنة" : "Inventory_Comparison")) : (ar ? "تقرير_الجرد_التجميعي" : "Consolidated_Inventory"),query.Year.ToString(NumberCulture),ScopeType(query,ar),names.Branch,names.Store};
        if(comparison && !string.IsNullOrWhiteSpace(status) && status != "All") parts.Add(FilterLabel(status,ar));
        if(comparison && filters != null){
            if (MerchandiseTypeFilter.IsActive(filters.MerchandiseType)) parts.Add(MerchandiseTypeFilter.Label(filters.MerchandiseType, ar));
            if (filters.ReviewOnly) parts.Add(ClassificationReviewFilter.Label(ar));
            var search = filters.ItemCode ?? filters.ItemName;
            if(!string.IsNullOrWhiteSpace(search)) parts.Add((ar ? "بحث_" : "Search_")+search);
            if(filters.WithoutUnit) parts.Add(ar ? "بدون وحدة" : "Without unit");
            else if(filters.UnitId is int unitId){
                var unit = await _context.Units.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==unitId,ct);
                parts.Add((ar ? "الوحدة_" : "Unit_")+(unit == null ? unitId.ToString(NumberCulture) : ar ? unit.UnitNameArabic : unit.UnitNameEnglish ?? unit.UnitNameArabic));
            }
            if(filters.CategoryId is int categoryId){
                var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==categoryId,ct);
                parts.Add((ar ? "التصنيف_" : "Category_")+(category == null ? categoryId.ToString(NumberCulture) : ar ? category.CategoryNameArabic : category.CategoryNameEnglish ?? category.CategoryNameArabic));
            }
        }
        parts.Add((ar ? "تصدير_" : "Export_")+ExportDate());
        return string.Join("_",parts.Select(SafeNamePart)) + (format == "excel" ? ".xlsx" : ".pdf");
    }
}
