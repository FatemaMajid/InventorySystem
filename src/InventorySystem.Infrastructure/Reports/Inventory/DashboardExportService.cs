using System.Globalization;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;
using InventorySystem.Application.Features.InventorySessions.Queries;
using System.Text.Json;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Common.Localization;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using MediatR;
using InventorySystem.Application.Features.InventorySessions.Queries.GetPotentialMatches;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService : IDashboardExportService
{
    private readonly ISender _sender;
    private readonly IApplicationDbContext _context;
    private const string Navy = "3C5C30";
    private const string Blue = "5C8048";
    private const string Pale = "EAF1E5";
    private const string Light = "F4F7F1";
    private const string Green = "15803D";
    private const string Red = "B91C1C";
    private static readonly CultureInfo NumberCulture = CultureInfo.GetCultureInfo("en-US");

    public DashboardExportService(ISender sender,IApplicationDbContext context){
        _sender = sender;
        _context = context;
    }
    private static byte[] Logo(bool pdf = false){
        using var source = typeof(DashboardExportService).Assembly.GetManifestResourceStream(pdf ? "ReportPdfLogo.png" : "ComparisonLogo.png") ?? throw new InvalidOperationException("ComparisonLogo.png");
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }
    private async Task<(string Branch,string Store)> Names(int id,bool ar,CancellationToken ct){
        var session = await _context.InventorySessions.AsNoTracking().Include(x => x.Branch).Include(x => x.Store).FirstAsync(x => x.Id == id && !x.IsDeleted,ct);
        return (ar ? session.Branch?.BranchNameArabic ?? "" : session.Branch?.BranchNameEnglish ?? session.Branch?.BranchNameArabic ?? "",ar ? session.Store?.StoreNameArabic ?? "" : session.Store?.StoreNameEnglish ?? session.Store?.StoreNameArabic ?? "");
    }
    private static bool Ar(string? language) => string.Equals(language,"ar",StringComparison.OrdinalIgnoreCase) || (language?.StartsWith("ar-",StringComparison.OrdinalIgnoreCase) ?? false);

    private static string T(string key,bool ar)
    {
        var aligned = DashboardExportLabels.Get(key,ar);
        if(aligned != null) return aligned;
        var localized = LocalizationService.Get("DashboardExport." + key,ar ? "ar" : "en");
        if(localized != "DashboardExport." + key) return localized;
        return key switch
        {
            "Title" => ar ? "تقرير لوحة معلومات الجرد" : "Inventory Dashboard Report",
            "SessionNumber" => ar ? "رقم الجلسة" : "Session Number",
            "SessionInfo" => ar ? "معلومات الجلسة" : "Session Information",
            "Status" => ar ? "الحالة" : "Status",
            "InventoryType" => ar ? "نوع الجرد" : "Inventory Type",
            "InventoryDate" => ar ? "تاريخ الجرد" : "Inventory Date",
            "Branch" => ar ? "الفرع" : "Branch",
            "Store" => ar ? "المخزن" : "Store",
            "BeforeFile" => ar ? "ملف قبل الجرد" : "Before File",
            "AfterFile" => ar ? "ملف بعد الجرد" : "After File",
            "Summary" => ar ? "الملخص" : "Summary",
            "TotalItems" => ar ? "إجمالي الأصناف" : "Total Items",
            "Match" => ar ? "متطابق" : "Match",
            "Increase" => ar ? "زيادة" : "Increase",
            "Decrease" => ar ? "نقص" : "Decrease",
            "NewlyCounted" => ar ? "صنف جديد بعد الجرد" : "Newly Counted",
            "FullyDepleted" => ar ? "أصناف ذات رصيد صفر بعد الجرد" : "Items with zero balance after inventory",
            "PriceChanged" => ar ? "تغير السعر" : "Price Changed",
            "UnitNotDefined" => ar ? "الوحدة غير معرفة" : "Unit Not Defined",
            "Quantity" => ar ? "الكميات" : "Quantities",
            "QuantityBefore" => ar ? "الكمية قبل" : "Quantity Before",
            "QuantityAfter" => ar ? "الكمية بعد" : "Quantity After",
            "QuantityIncrease" => ar ? "زيادة الكمية" : "Quantity Increase",
            "QuantityDecrease" => ar ? "نقص الكمية" : "Quantity Decrease",
            "QuantityDifference" => ar ? "فرق الكمية" : "Quantity Difference",
            "Financial" => ar ? "القيم المالية" : "Financial Summary",
            "ValueBefore" => ar ? "القيمة قبل" : "Value Before",
            "ValueAfter" => ar ? "القيمة بعد" : "Value After",
            "Difference" => ar ? "الفرق" : "Difference",
            "DifferencePercent" => ar ? "نسبة الفرق" : "Difference Percentage",
            "Statuses" => ar ? "حالات الأصناف" : "Item Statuses",
            "Count" => ar ? "العدد" : "Count",
            "Percentage" => ar ? "النسبة" : "Percentage",
            "NoData" => ar ? "لا توجد بيانات" : "No Data",
            "Attention" => ar ? "أصناف تحتاج متابعة" : "Items Requiring Attention",
            "Total" => ar ? "الإجمالي" : "Total",
            "AttentionNote" => ar ? "الإجمالي يحسب كل صنف مرة واحدة؛ قد ينتمي الصنف إلى أكثر من مؤشر." : "Each item is counted once in the total; items may belong to multiple indicators.",
            "TopDifferences" => ar ? "أعلى فروقات القيمة" : "Top Value Differences",
            "ItemCode" => ar ? "رمز الصنف" : "Item Code",
            "ItemName" => ar ? "اسم الصنف" : "Item Name",
            "ValueDifference" => ar ? "فرق القيمة" : "Value Difference",
            "Generated" => ar ? "تاريخ إنشاء التقرير" : "Generated",
            "Page" => ar ? "صفحة" : "Page",
            "Of" => ar ? "من" : "of",
            "StatusIncrease" => ar ? "زيادة" : "Increase",
            "StatusDecrease" => ar ? "نقص" : "Decrease",
            "StatusMatch" => ar ? "متطابق" : "Match",
            "StatusNewlyCounted" => ar ? "صنف جديد" : "Newly Counted",
            "StatusFullyDepleted" => ar ? "أصناف ذات رصيد صفر بعد الجرد" : "Items with zero balance after inventory",
            "InventoryTypeFull" => ar ? "جرد شامل" : "Full",
            "InventoryTypePartial" => ar ? "جرد جزئي" : "Partial",
            _ => key
        };
    }

    private static string Label(string? value,bool ar)
    {
        if(string.IsNullOrWhiteSpace(value)) return "—";
        var key = value.Trim().Replace(" ","").Replace("_","").Replace("-","");
        return T(key,ar);
    }
    private static string StatusLabel(string? value,bool ar)
    {
        if(string.IsNullOrWhiteSpace(value)) return "—";
        var key = value.Trim().Replace(" ","").Replace("_","").Replace("-","");
        return T("Status" + key,ar);
    }
    private static string? InventoryStatusHighlight(string label, bool ar)
    {
        if (label == StatusLabel("NewlyCounted", ar))
            return "#CFE8FA";

        if (label == StatusLabel("FullyDepleted", ar))
            return "#FFE5A6";

        return null;
    }

    private static string N(decimal value) => InventoryPdfLayout.Number(value);
    private static string N(int value) => value.ToString("N0",NumberCulture);
    // Display-only formatting: stored quantities, magnitudes, totals and chart weights remain unchanged.
    private static string SignedAmount(decimal value) => InventoryPdfLayout.SignedNumber(value);
    private static string DirectionalAmount(decimal value,int direction) => SignedAmount(direction==0?value:direction*Math.Abs(value));
    private static string ComparisonAmount(string key,decimal value) => key switch {
        "quantityIncrease" or "valueIncrease" => DirectionalAmount(value,1),
        "quantityDecrease" or "valueDecrease" => DirectionalAmount(value,-1),
        "quantityDifference" or "valueDifference" => SignedAmount(value), _ => N(value)
    };
    private static string? NetComparisonHighlight(decimal value) => value<0?"#F8D9D9":value>0?"#BCE9CD":null;
    private static int? AmountDirection(string label,bool ar){
        if(new[]{T("QuantityIncrease",ar),T("PositiveValue",ar),ar?"قيمة الزيادة":"Value increase",ar?"مجموع الزيادة بالكمية":"Total quantity increase"}.Contains(label))return 1;
        if(new[]{T("QuantityDecrease",ar),T("NegativeValue",ar),ar?"قيمة النقص":"Value decrease",ar?"مجموع النقص بالكمية":"Total quantity decrease"}.Contains(label))return -1;
        if(new[]{T("Difference",ar),T("QuantityDifference",ar),T("ValueDifference",ar),T("DifferencePercent",ar),T("QuantityPercent",ar)}.Contains(label))return 0;
        return null;
    }
    private static string ReportAmount(string label,decimal value,bool ar) => AmountDirection(label,ar) is int direction?DirectionalAmount(value,direction):N(value);
    private static string SignedExcelFormat(decimal value,int? direction){
        if(direction==null)return ExcelNumberFormat(value);
        var digits=decimal.Truncate(value)==value?"#,##0":"#,##0.##";
        return direction==-1?$"\"-\"{digits};\"-\"{digits};0":direction==1?$"\"+\"{digits};\"+\"{digits};0":$"\"+\"{digits};\"-\"{digits};0";
    }
    private static string P(decimal value) => InventoryPdfLayout.Number(value) + "%";
    private static string Date(DateTime value) => value.ToString("dd/MM/yyyy",CultureInfo.InvariantCulture);
    private static string PdfColor(decimal value) => value < 0 ? Red : value > 0 ? Green : Navy;

    private static readonly string[] TotalKeys = {"count","quantityBefore","quantityAfter","quantityIncrease","quantityDecrease","priceSumBefore","priceSumAfter","valueBefore","valueAfter","valueIncrease","valueDecrease","valueDifference"};
    private static string CategoryTitle(bool ar) => ar ? "إجماليات التصنيفات" : "Category totals";
    private static string CategoryLabel(string key,bool ar) => key switch {
        "increase" => T("Increase",ar), "decrease" => T("Decrease",ar), "match" => T("Match",ar),
        "newlyCounted" => T("NewlyCounted",ar), "fullyDepleted" => ar ? "أصناف ذات رصيد صفر بعد الجرد" : "Items with zero balance after inventory",
        "priceChanged" => T("PriceChanged",ar), "unitNotDefined" => T("UnitNotDefined",ar), "offsetting" => T("PotentialMatches",ar), "doubled" => T("Doubled",ar), _ => T("Total",ar)
    };
    private static string[] TotalHeaders(bool ar) => new[]{ar?"التصنيف / الموقع":"Category / Location",ar?"عدد الأصناف":"Items",T("QuantityBefore",ar),T("QuantityAfter",ar),T("QuantityIncrease",ar),T("QuantityDecrease",ar),ar?"مجموع أسعار المستهلك قبل":"Sum of consumer prices before",ar?"مجموع أسعار المستهلك بعد":"Sum of consumer prices after",T("ValueBefore",ar),T("ValueAfter",ar),ar?"قيمة الزيادة":"Value increase",ar?"قيمة النقص":"Value decrease",T("Difference",ar)};
    private static object?[] TotalCells(string name,JsonElement data) => new object?[]{name}.Concat(TotalKeys.Select(k => data.TryGetProperty(k,out var v) && v.ValueKind == JsonValueKind.Number ? (object?)v.GetDecimal() : null)).ToArray();
    private static IEnumerable<object?[]> CategoryRows(JsonElement categories,bool ar) => categories.EnumerateObject().Select(x => TotalCells(CategoryLabel(x.Name,ar),x.Value));
    private static JsonElement Json(object value) => JsonSerializer.SerializeToElement(value,new JsonSerializerOptions(JsonSerializerDefaults.Web));
    private static string CombinedTypeLabel(bool ar) => ar?"سنوي ونصف سنوي":"Annual and semiannual";
    private static string ScopeType(GetConsolidatedDashboardQuery query,bool ar) => query.CombineTypes?CombinedTypeLabel(ar):Label(query.InventoryType.ToString(),ar);
    private static string CombinedNotice(bool ar) => ar?"المجاميع لجميع جلسات النوعين؛ قد يتكرر الصنف والموقع بين الفترتين، ولا تمثل رصيد مخزون لحظة واحدة.":"Totals across both count types; items and locations may recur between periods. Not a single-date stock balance.";
    private static bool IsCombined(JsonElement result) => result.TryGetProperty("combinedTypes",out var combined)&&combined.ValueKind==JsonValueKind.True;
    private static string ReadName(JsonElement row,string field,bool ar){
        var value=!ar && row.TryGetProperty(field+"English",out var english) && !string.IsNullOrWhiteSpace(english.GetString()) ? english.GetString()! : row.TryGetProperty(field,out var name) ? name.GetString() ?? "—" : "—";
        return field=="storeName" && IsCombined(row) && row.TryGetProperty("inventoryType",out var type) ? value+" — "+Label(type.GetString(),ar) : value;
    }
    private static string[] TypeSummaryHeaders(bool ar)=>new[]{T("InventoryType",ar),ar?"الجلسات":"Sessions",ar?"سجلات الأصناف":"Item records",T("QuantityBefore",ar),T("QuantityAfter",ar),T("ValueBefore",ar),T("ValueAfter",ar),T("Difference",ar)};
    private static object?[][] TypeSummaryRows(JsonElement result,bool ar) => result.GetProperty("typeTotals").EnumerateArray().Select(x=>{
        var t=x.GetProperty("totals");
        return new object?[]{Label(x.GetProperty("inventoryType").GetString(),ar),x.GetProperty("sessionCount").GetInt32(),t.GetProperty("count").GetInt32(),t.GetProperty("quantityBefore").GetDecimal(),t.GetProperty("quantityAfter").GetDecimal(),t.GetProperty("valueBefore").GetDecimal(),t.GetProperty("valueAfter").GetDecimal(),t.GetProperty("valueDifference").GetDecimal()};
    }).ToArray();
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
    private static string LocationNote((string Branch,string Store) names,bool ar) => $"{T("Branch",ar)}: {names.Branch}   |   {T("Store",ar)}: {names.Store}";
    private static string InventoryTitle(bool ar,string type,int year) => ar
        ? $"التقرير الإجمالي لنتائج الجرد {(type == "Annual" ? "السنوي" : type == "SemiAnnual" ? "نصف السنوي" : Label(type,ar))} {year}"
        : $"{Label(type,ar)} Results Report {year}";
    private static string Division(bool ar) => ar ? "شعبة الحاسبة و التدقيق" : "Computer and Audit Division";
    private static void ReportFooter(IContainer container,bool ar) => InventoryPdfLayout.Footer(container,
        InventoryPdfLayout.FooterDate(DateTimeOffset.UtcNow,ar),T("Page",ar),T("Of",ar),Division(ar));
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
    private static object?[][] SummaryRows(JsonElement totals,bool ar) => TotalHeaders(ar).Skip(1).Zip(TotalKeys,(label,key)=>new object?[]{label,totals.TryGetProperty(key,out var value) && value.ValueKind == JsonValueKind.Number ? (object?)value.GetDecimal() : null}).ToArray();
    private static IXLWorksheet BrandedExcelSheet(XLWorkbook book,string sheetName,string title,bool ar,int count,string note,bool wide=false){
        var ws = book.Worksheets.Add(sheetName);
        ws.RightToLeft=ar; ws.ShowGridLines=false; ws.Style.Font.FontName="Cairo"; ws.Style.Font.FontSize=14; ws.Style.Font.Bold=true; ws.Style.Font.FontColor=XLColor.Black;
        ws.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Center; ws.Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;
        for(var i=0;i<count;i++) ws.Column(i+1).Width=count==2 ? (i==0?65:45) : count==3 ? 36 : i==0 ? 38 : (wide && (i==3||i==4||i==5)) ? 34 : 25;
        ws.Rows(1,6).Height=36;
        var widths=Enumerable.Range(1,count).Select(i=>(int)Math.Round(ws.Column(i).Width*7+5)).ToArray();
        var logoWidth=Math.Min(1000,widths.Sum()-16);
        var offset=Math.Max(0,(widths.Sum()-logoWidth)/2); var anchor=1;
        foreach(var pixels in widths){if(offset<pixels)break;offset-=pixels;anchor++;}
        using var logo = new MemoryStream(Logo()); ws.AddPicture(logo).MoveTo(ws.Cell(1,anchor),offset,4).WithSize(logoWidth,(int)Math.Round(logoWidth*477d/1774d));
        var titleRange=ws.Range(7,1,7,count); titleRange.Merge(); ws.Cell(7,1).Value=title; ws.Row(7).Height=30;
        titleRange.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); titleRange.Style.Font.FontColor=XLColor.Black; titleRange.Style.Font.Bold=true; titleRange.Style.Font.FontSize=18;
        var noteRange=ws.Range(8,1,9,count); noteRange.Merge(); ws.Cell(8,1).Value=note; noteRange.Style.Alignment.WrapText=true; noteRange.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); ws.Rows(8,9).Height=30;
        return ws;
    }
    private static void BrandedExcelData(XLWorkbook book,string sheetName,string title,bool ar,string[] headers,IEnumerable<object?[]> rows,string note,bool wide=false,string? grouped=null){
        var count=headers.Length;
        var ws=BrandedExcelSheet(book,sheetName,title,ar,count,note,wide);
        var headerRow=11;
        if(grouped!=null){
            void Group(int first,int last,string label){
                var range=ws.Range(11,first,11,last); if(first!=last) range.Merge();
                ws.Cell(11,first).Value=label; range.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale);
                range.Style.Font.Bold=true; range.Style.Alignment.WrapText=true; ExcelGrid(range);
            }
            var qty=ar?"الكميات":"Quantities"; var prices=ar?"أسعار المستهلك":"Consumer prices"; var money=ar?"القيم المالية (د.ع)":"Financial values (IQD)";
            if(grouped=="status"){Group(1,2,ar?"حالة الأصناف":"Item status");Group(3,4,qty);Group(5,6,prices);Group(7,8,money);Group(9,9,T("Percentage",ar));}
            else if(grouped=="sessions"){Group(1,4,ar?"معلومات الجرد":"Inventory information");Group(5,8,qty);Group(9,13,money);}
            else {Group(1,2,ar?"التصنيف / الموقع":"Category / location");Group(3,6,qty);Group(7,8,prices);Group(9,13,money);}
            ws.Row(11).Height=25; headerRow=12;
        }
        var header=ws.Range(headerRow,1,headerRow,count);
        for(var i=0;i<count;i++) ws.Cell(headerRow,i+1).Value=headers[i];
        header.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); header.Style.Font.FontColor=XLColor.Black; header.Style.Font.Bold=true; header.Style.Alignment.WrapText=true; ws.Row(headerRow).Height=50;
        var row=headerRow+1;
        var totalRow=0;
        foreach(var values in rows){
            for(var i=0;i<values.Length;i++){
                var cell=ws.Cell(row,i+1); cell.Value=XLCellValue.FromObject(values[i] ?? "—");
                cell.Style.Alignment.WrapText=values[i] is string;
                if(values[i] is decimal or int or long) cell.Style.NumberFormat.Format=SignedExcelFormat(Convert.ToDecimal(values[i],CultureInfo.InvariantCulture),AmountDirection(headers[i],ar));
                if(headers[i]==T("Percentage",ar) && values[i] is decimal) cell.Style.NumberFormat.Format=grouped=="status"?"0.##%":"0.##\"%\"";
            }
            var range=ws.Range(row,1,row,count); if(row%2==0) range.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Light);
            if(values.FirstOrDefault() is string label && (label=="الإجمالي"||label=="Total")){range.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale);range.Style.Font.Bold=true;totalRow=row;}
            ws.Row(row++).Height=wide && values.LastOrDefault() is string statusText && statusText.Contains('\n') ? 78 : wide ? 43 : 34;
        }
        if(row==headerRow+1) ws.Cell(row++,1).Value=T("NoData",ar);
        ExcelGrid(ws.Range(headerRow,1,row-1,count));
        if(count>2) ws.Range(headerRow,1,totalRow==row-1?Math.Max(headerRow,totalRow-1):row-1,count).SetAutoFilter();
        ws.PageSetup.PageOrientation=XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1,0);
    }
    private static string ExcelNumberFormat(decimal value) => decimal.Truncate(value)==value ? "#,##0;(#,##0);0" : "#,##0.##;(#,##0.##);0";
    private static void ExcelGrid(IXLRange range){
        range.Style.Border.OutsideBorder=XLBorderStyleValues.Thin;
        range.Style.Border.OutsideBorderColor=XLColor.Black;
        range.Style.Border.InsideBorder=XLBorderStyleValues.Thin;
        range.Style.Border.InsideBorderColor=XLColor.Black;
    }
    private static void ExcelQuantitySummary(IXLWorksheet ws,int firstRow,int firstColumn,int span,decimal before,decimal after,decimal increase,decimal decrease,decimal net,bool ar){
        void Metric(int column,int labelStart,int labelEnd,int valueStart,int valueEnd,string label,decimal value,int width){
            var labels=ws.Range(labelStart,column,labelEnd,column+width-1);
            var numbers=ws.Range(valueStart,column,valueEnd,column+width-1);
            if(labelStart!=labelEnd || width>1) labels.Merge();
            if(valueStart!=valueEnd || width>1) numbers.Merge();
            ws.Cell(labelStart,column).Value=label;
            ws.Cell(valueStart,column).Value=value;
            labels.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale);
            labels.Style.Alignment.WrapText=true;
            labels.Style.Font.Bold=true; numbers.Style.Font.Bold=true;
            labels.Style.Font.FontColor=XLColor.Black; numbers.Style.Font.FontColor=XLColor.Black;
            numbers.Style.Font.FontSize=16; numbers.Style.NumberFormat.Format=SignedExcelFormat(value,AmountDirection(label,ar));
            ExcelGrid(labels); ExcelGrid(numbers);
        }
        var r=firstRow; var c=firstColumn;
        Metric(c,r,r+1,r+2,r+3,T("QuantityBefore",ar),before,span);
        Metric(c+span,r,r+1,r+2,r+3,T("QuantityAfter",ar),after,span);
        Metric(c+2*span,r,r,r+1,r+1,ar?"مجموع الزيادة بالكمية":"Total quantity increase",Math.Abs(increase),span);
        Metric(c+2*span,r+2,r+2,r+3,r+3,ar?"مجموع النقص بالكمية":"Total quantity decrease",Math.Abs(decrease),span);
        Metric(c,r+4,r+4,r+5,r+5,T("QuantityDifference",ar),net,span*3);
        var range=ws.Range(r,c,r+5,c+3*span-1);
        range.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Center;
        range.Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;
        ws.Rows(r,r+5).Height=26;
    }
    private static void ExcelStatusData(XLWorkbook book,string title,bool ar,JsonElement categories,decimal[] totals,string note,bool matchedCountOnly=false){
        var name=T("Statuses",ar);
        BrandedExcelData(book,name,title,ar,StatusHeaders(ar),StatusRows(categories,totals,ar,excel:true,matchedCountOnly:matchedCountOnly),matchedCountOnly?note+" | "+CountOnlyNote(ar):note,grouped:"status");
        var ws=book.Worksheet(name);
        ws.Column(1).Width=38; ws.Column(2).Width=16; ws.Columns(3,8).Width=25; ws.Column(9).Width=14;
    }
    private static string[] PickHeaders(string[] values,int[] indexes) => indexes.Select(i=>values[i]).ToArray();
    private static object?[][] PickRows(IEnumerable<object?[]> rows,int[] indexes) => rows.Select(row=>indexes.Select(i=>row[i]).ToArray()).ToArray();
    internal static bool HasDataNotice(string? state) => state is "BeforeEmpty" or "AfterEmpty" or "BothEmpty";
    internal static string DataStateTitle(bool ar) => ar ? "ملاحظة" : "Note";
    internal static string DataStateText(string? state,bool ar) => state switch {
        "BeforeEmpty" => ar ? "لا توجد أصناف قبل الجرد، وتوجد أصناف بعده." : "No items before inventory; items are present after inventory.",
        "AfterEmpty" => ar ? "توجد أصناف قبل الجرد، ولا توجد أصناف بعده." : "Items are present before inventory; no items after inventory.",
        "BothEmpty" => ar ? "لا توجد أصناف قبل الجرد وبعده. المستودع محتسب بإجماليات صفر." : "No items before or after inventory. The warehouse is included with zero totals.",
        "BothPresent" => ar ? "توجد أصناف قبل الجرد وبعده." : "Items are present before and after inventory.",
        _ => "—"
    };
    private static string ScopeStateTitle(bool ar) => ar ? "ملاحظات الجرد" : "Inventory notes";
    private static string ScopeStateNote(bool ar) => ar ? "المستودعات المبينة أدناه محسوبة ضمن الجرد." : "The warehouses listed below are included in the inventory.";
    private static string[] ScopeStateHeaders(bool ar) => new[]{T("Branch",ar),T("Store",ar),DataStateTitle(ar)};
    private static object?[][] ScopeStateRows(IEnumerable<InventorySessionDataState> sessions,bool ar) => sessions.Where(x=>HasDataNotice(x.DataState)).OrderBy(x=>x.BranchId).ThenBy(x=>x.StoreId).ThenBy(x=>x.Id).Select(x=>new object?[]{ar?x.BranchName:x.BranchNameEnglish??x.BranchName,ar?x.StoreName:x.StoreNameEnglish??x.StoreName,DataStateText(x.DataState,ar)}).ToArray();
    private static object?[][] ScopeStateRows(IEnumerable<JsonElement> sessions,bool ar) => sessions.Where(x=>x.TryGetProperty("dataState",out var state)&&HasDataNotice(state.GetString())).OrderBy(x=>x.GetProperty("branchId").GetInt32()).ThenBy(x=>x.GetProperty("storeId").GetInt32()).Select(x=>new object?[]{ReadName(x,"branchName",ar),ReadName(x,"storeName",ar),DataStateText(x.GetProperty("dataState").GetString(),ar)}).ToArray();
    private static void ExcelScopeStates(XLWorkbook book,string title,bool ar,object?[][] rows){
        if(rows.Length==0)return;
        BrandedExcelData(book,ScopeStateTitle(ar),title,ar,ScopeStateHeaders(ar),rows,ScopeStateNote(ar),true);
        var ws=book.Worksheet(ScopeStateTitle(ar)); ws.Column(1).Width=30; ws.Column(2).Width=38; ws.Column(3).Width=75;
        ws.Rows(12,11+rows.Length).Height=42;
    }
    private static void PdfScopeStates(ColumnDescriptor c,bool ar,object?[][] rows,bool highlight=true){
        if(rows.Length==0)return;
        c.Item().PaddingVertical(4).Column(notes=>{
            notes.Item().Text(ScopeStateTitle(ar)).Bold();
            foreach(var row in rows) notes.Item().PaddingTop(2).Text(t=>{
                var span=t.Span($"{row[0]} — {row[1]}: {row[2]}").FontSize(14);
                span.Bold().FontColor(Colors.Black);
                if(highlight) span.BackgroundColor(InventoryPdfLayout.HighlightGreen);
            });
        });
    }
    internal static byte[] RenderPairComparison(GetInventoryComparisonResponse result,string format,bool ar,string title,string branch,List<(string Label,string Value)> fields,bool showLocation){
        var summaryOnly = format == "filtered-summary";
        if (summaryOnly) title = FilteredComparisonPdf.SummaryTitle(ar) + " — " + title;
        var pairs = result.Pairs ?? throw new InvalidOperationException("Pair export requires pair results.");
        var totals = Json(result.FilteredTotals!);
        var pairTitle = T("PotentialMatches",ar);
        var pairNote = $"{T("PairCount",ar)}: {N(pairs.Count)} | {T("Tolerance",ar)}: 25% — {T("PotentialNote",ar)}";
        var summaryTitle = ar?"إجماليات الأصناف المفلترة دون تكرار":"Filtered item totals without duplicates";
        var summaryNote = ar?"الأزواج مقترحات للمراجعة؛ الإجماليات للأصناف المطابقة للفلتر دون تكرار، وليست مجموع صفوف الأزواج.":"Pairs are review suggestions; totals count matching filtered items once, not pair rows.";
        fields.Add((T("PairCount",ar),N(pairs.Count)));
        fields.Add((ar?"عدد الأصناف المفلترة":"Filtered items",totals.TryGetProperty("count",out var count)?count.ToString():"0"));
        var headers = showLocation ? new[]{T("Branch",ar),T("Store",ar)}.Concat(PairHeaders(ar)).ToArray() : PairHeaders(ar);
        var rows = pairs.Select(x => showLocation ? new object?[]{x.BranchName,x.StoreName}.Concat(PairCells(x,ar)).ToArray() : PairCells(x,ar));
        if(format == "excel"){
            using var book = new XLWorkbook();
            var note = string.Join(" | ",fields.Select(x=>$"{x.Label}: {x.Value}"));
            // Same headers, cell order, branding and filtering as the dashboard pair worksheet.
            BrandedExcelData(book,pairTitle,title+" — "+pairTitle,ar,headers,rows,note+" | "+pairNote,true);
            BrandedExcelData(book,T("Summary",ar),summaryTitle,ar,new[]{ar?"المؤشر":"Metric",ar?"الإجمالي":"Total"},SummaryRows(totals,ar),note+" | "+summaryNote);
            if(showLocation) ExcelScopeStates(book,title,ar,ScopeStateRows(result.ScopeDataStates,ar));
            using var stream = new MemoryStream(); InventoryPrintExcel.Apply(book);book.SaveAs(stream); return stream.ToArray();
        }
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();
        return Document.Create(root=>root.Page(page=>{
            page.Size(PageSizes.A3.Landscape()); page.Margin(25); if(ar) page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(15).FontColor(Colors.Black).Bold());
            InventoryPdfLayout.Frame(page);
            page.Header().Column(h=>InventoryPdfLayout.Header(h,Logo(true),title,InventoryPdfLayout.BranchHeading(branch,ar)));
            page.Content().Column(c=>{
                InventoryPdfLayout.InventoryInfo(c,ar?"معلومات الجرد":"Inventory information",fields.Select(x=>(x.Label==(ar?"نوع النتائج":"Result category")?(ar?"نوع المقارنة":"Comparison type"):x.Label,x.Value)).ToArray());
                var stateRows = ScopeStateRows(result.ScopeDataStates, ar);
                FilteredComparisonPdf.Totals(c, ar, SummaryRows(totals, ar)
                    .Select(metric => (metric[0]?.ToString() ?? "",
                        metric[1] is decimal number ? N(number) : "—")).ToArray(), summaryTitle);
                c.Item().PaddingTop(8).Text(summaryNote).FontSize(12);
                if (!summaryOnly && pairs.Count > 0)
                {
                    if (showLocation) FilteredComparisonPdf.ScopeNotice(c, ar, stateRows.Length);
                    PdfData(c, pairTitle, headers, rows, ar, pairNote,
                        customWidths: showLocation ? new float[] {95,105,65,145,100,65,65,145,100,65,70,55,65} : null);
                }
                if (showLocation) PdfScopeStates(c, ar, stateRows);

            });
            ReportFooter(page.Footer(),ar);
        })).GeneratePdf();
    }
    public async Task<byte[]> ExportConsolidatedComparisonAsync(GetInventoryComparisonQuery query,string format,string language,CancellationToken cancellationToken){
        var summaryOnly = format == "filtered-summary";
        var pairView = string.Equals(query.Status?.Trim(),"Offsetting",StringComparison.OrdinalIgnoreCase);
        var result = await _sender.Send(query with { PairView = pairView, PageNumber = 1, PageSize = 0 },cancellationToken);
        var ar = Ar(language);
        var scope = query.Scope!;
        var title = $"{(ar ? "نتائج مقارنة الجرد" : "Inventory Comparison")} — {Label(scope.InventoryType.ToString(),ar)} {scope.Year}";
        var names = await ScopeNames(scope,ar,cancellationToken);
        var note = $"{scope.Year} | {Label(scope.InventoryType.ToString(),ar)} | {LocationNote(names,ar)} | {FilterLabel(query.Status,ar)} | {(ar?"عدد الأصناف":"Items")}: {result.TotalCount} | {query.ItemCode ?? query.ItemName ?? ""}";
        if (MerchandiseTypeFilter.IsActive(query.MerchandiseType)) note += $" | {MerchandiseTypeFilter.Heading(ar)}: {MerchandiseTypeFilter.Label(query.MerchandiseType, ar)}";
        if (query.ReviewOnly) note += $" | {ClassificationReviewFilter.Label(ar)}";
        if(pairView){
            var fields = new List<(string Label,string Value)> {
                (T("InventoryType",ar),Label(scope.InventoryType.ToString(),ar)), (ar?"السنة":"Year",scope.Year.ToString(NumberCulture)),
                (T("Branch",ar),names.Branch), (T("Store",ar),names.Store),
                (ar?"نوع النتائج":"Result category",FilterLabel(query.Status,ar))
            };
            if (MerchandiseTypeFilter.IsActive(query.MerchandiseType)) fields.Add((MerchandiseTypeFilter.Heading(ar), MerchandiseTypeFilter.Label(query.MerchandiseType, ar)));
            if (query.ReviewOnly) fields.Add((ar ? "مراجعة التصنيف" : "Classification review", ClassificationReviewFilter.Label(ar)));
            if(!string.IsNullOrWhiteSpace(query.ItemCode ?? query.ItemName)) fields.Add((ar?"بحث":"Search",query.ItemCode ?? query.ItemName ?? ""));
            if(query.WithoutUnit) fields.Add((T("Unit",ar),ar?"بدون وحدة":"Without unit"));
            else if(query.UnitId.HasValue) fields.Add((T("Unit",ar),query.UnitId.Value.ToString(NumberCulture)));
            if(query.CategoryId.HasValue) fields.Add((ar?"التصنيف":"Category",query.CategoryId.Value.ToString(NumberCulture)));
            return RenderPairComparison(result,format,ar,title,names.Branch,fields,true);
        }
        if (summaryOnly) title = FilteredComparisonPdf.SummaryTitle(ar) + " — " + title;
        var headers = new[]{T("Branch",ar),T("Store",ar),T("ItemCode",ar),T("ItemName",ar),T("ItemName2",ar),ar?"التصنيف":"Category",T("Unit",ar),T("QuantityBefore",ar),T("QuantityAfter",ar),ar?"فرق الكمية":"Quantity difference",T("Percentage",ar),ar?"السعر قبل الجرد":"Price before",ar?"السعر بعد الجرد":"Price after",T("ValueBefore",ar),T("ValueAfter",ar),T("Difference",ar),ar?"الحالة":"Status"};
        var rows = result.Items.Select(x => new object?[]{ar?x.BranchName:x.BranchNameEnglish??x.BranchName,ar?x.StoreName:x.StoreNameEnglish??x.StoreName,x.ItemCode,x.ItemName1,x.ItemName2,x.CategoryName,x.UnitName,x.QuantityBefore,x.QuantityAfter,x.QuantityDifference,x.DifferencePercentage,x.ConsumerPriceBefore,x.ConsumerPriceAfter,x.BeforeValue,x.AfterValue,x.ValueDifference,MerchandiseClassificationReview.AppendToStatus(FilterLabel(x.Status,ar),x.MerchandiseReviewReason,ar)}).ToArray();
        var totals = Json(result.FilteredTotals!);
                if(format == "excel"){
            using var book = new XLWorkbook();
            BrandedExcelData(book,ar?"الملخص":"Summary",title,ar,new[]{ar?"المؤشر":"Metric",ar?"الإجمالي":"Total"},SummaryRows(totals,ar),note);
            decimal V(string key)=>totals.TryGetProperty(key,out var number)&&number.ValueKind==JsonValueKind.Number?number.GetDecimal():0m;
            var totalRow=new object?[]{ar?"الإجمالي":"Total",null,null,null,null,null,null,V("quantityBefore"),V("quantityAfter"),V("quantityAfter")-V("quantityBefore"),null,V("priceSumBefore"),V("priceSumAfter"),V("valueBefore"),V("valueAfter"),V("valueDifference"),null};
            BrandedExcelData(book,ar?"نتائج المقارنة":"Comparison",title,ar,headers,rows.Append(totalRow),note,true);
            ExcelScopeStates(book,title,ar,ScopeStateRows(result.ScopeDataStates,ar));
            foreach(var sheet in book.Worksheets){var used=sheet.RangeUsed(); if(used!=null){used.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Center;used.Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;}}
            using var stream=new MemoryStream();InventoryPrintExcel.Apply(book);book.SaveAs(stream);return stream.ToArray();
        }
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();
        return Document.Create(root=>root.Page(page=>{
            page.Size(PageSizes.A3.Landscape());page.Margin(25);if(ar)page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(15).FontColor(Colors.Black).Bold());
            InventoryPdfLayout.Frame(page);
            page.Header().Column(h => InventoryPdfLayout.Header(h,Logo(true),title,InventoryPdfLayout.BranchHeading(names.Branch,ar)));
            page.Content().Column(c=>{
                var fields = new List<(string Label,string Value)> {
                    (T("InventoryType",ar),Label(scope.InventoryType.ToString(),ar)),
                    (ar?"السنة":"Year",scope.Year.ToString(NumberCulture)),
                    (T("Store",ar),names.Store),
                    (ar?"عدد الأصناف":"Items",N(result.TotalCount))
                };
                fields.Add((ar?"نوع المقارنة":"Comparison type",FilterLabel(query.Status,ar)));
                if (MerchandiseTypeFilter.IsActive(query.MerchandiseType)) fields.Add((MerchandiseTypeFilter.Heading(ar), MerchandiseTypeFilter.Label(query.MerchandiseType, ar)));
                if (query.ReviewOnly) fields.Add((ar ? "مراجعة التصنيف" : "Classification review", ClassificationReviewFilter.Label(ar)));
                var search = query.ItemCode ?? query.ItemName;
                if(!string.IsNullOrWhiteSpace(search)) fields.Add((ar?"بحث":"Search",search));
                if (query.WithoutUnit) fields.Add((T("Unit", ar), ar ? "بدون وحدة" : "Without unit"));
                else if (query.UnitId.HasValue) fields.Add((T("Unit", ar), query.UnitId.Value.ToString(NumberCulture)));
                if (query.CategoryId.HasValue) fields.Add((ar ? "التصنيف" : "Category", query.CategoryId.Value.ToString(NumberCulture)));

                InventoryPdfLayout.InventoryInfo(c, ar ? "معلومات الجرد" : "Inventory information", fields.ToArray());

                var stateRows = ScopeStateRows(result.ScopeDataStates, ar);
                FilteredComparisonPdf.Totals(c, ar, SummaryRows(totals, ar)
                    .Select(metric => (metric[0]?.ToString() ?? "",
                        metric[1] is decimal number ? ReportAmount(metric[0]?.ToString() ?? "", number, ar) : "—"))
                    .ToArray());

                if (!summaryOnly && rows.Length > 0)
                {
                    FilteredComparisonPdf.ScopeNotice(c, ar, stateRows.Length);
                    PdfData(c, ar ? "نتائج المقارنة" : "Comparison results", headers, rows, ar, compact:true);
                }
                PdfScopeStates(c, ar, stateRows);

            });
            ReportFooter(page.Footer(),ar);
        })).GeneratePdf();
    }
    public async Task<byte[]> ExportConsolidatedAsync(GetConsolidatedDashboardQuery query,string format,string language,CancellationToken cancellationToken){
        var result = Json(await _sender.Send(query,cancellationToken));
        var ar = Ar(language);
        var title = query.CombineTypes ? (ar?$"التقرير التجميعي للجرد السنوي والنصف سنوي {query.Year}":$"Combined annual and semiannual inventory report {query.Year}") : InventoryTitle(ar,query.InventoryType.ToString(),query.Year);
        if(format == "executive") return await ConsolidatedExecutiveAsync(query,result,ar,cancellationToken);
        if(format == "recommendations") return await ConsolidatedRecommendationsAsync(query,result,ar,cancellationToken);
        var names = await ScopeNames(query,ar,cancellationToken);
        if(format != "excel") return RenderConsolidatedPdf(query,result,ar,title,names);
        var sessionRows = result.GetProperty("sessions").EnumerateArray().ToArray();
        var stateRows=ScopeStateRows(sessionRows,ar);
        var branches = result.GetProperty("branches").EnumerateArray().ToArray();
        var scope = query.IsSingleBranch ? sessionRows.Select(x => ReadName(x,"storeName",ar)).ToArray() : branches.Select(x => ReadName(x,"branchName",ar)).ToArray();
        var comparison = (query.IsSingleBranch ? sessionRows : branches).Select((x,i) => TotalCells(scope[i],x.GetProperty("totals"))).Append(TotalCells(ar?"الإجمالي":"Total",result.GetProperty("totals"))).ToArray();
        var dates = sessionRows.Select(x => x.GetProperty("inventoryDate").GetDateTime().Date).OrderBy(x => x).ToArray();
        var dateRange = dates.Length == 0 ? "—" : dates[0] == dates[^1] ? Date(dates[0]) : $"{Date(dates[0])} — {Date(dates[^1])}";
        var sessionInfo = new (string Label,string Value)[]{
            (T("Status",ar),sessionRows.Length == 0 ? T("NoData",ar) : Label("Completed",ar)),
            (T("InventoryType",ar),ScopeType(query,ar)),
            (ar ? "السنة" : "Year",query.Year.ToString(NumberCulture)),
            (T("InventoryDate",ar),dateRange),
            (T("Branch",ar),names.Branch),(T("Store",ar),names.Store),
            (ar ? "عدد الجلسات المحتسبة" : "Included sessions",N(sessionRows.Length)),
            (ar ? "عدد الفروع المحتسبة" : "Included branches",N(branches.Length))
        };
        var sessionHeaders = new[]{T("Branch",ar),T("Store",ar),T("InventoryDate",ar),T("SessionNumber",ar)}.Concat(TotalHeaders(ar).Skip(1)).ToArray();
        var compareTitle = ar ? "مقارنة الفروع والمستودعات" : "Location comparison";
        var sessionsTitle = ar ? "الجلسات المحتسبة" : "Included sessions";
        var before = (query.IsSingleBranch ? sessionRows : branches).Select((x,i)=>(scope[i],x.GetProperty("totals").GetProperty("valueBefore").GetDecimal())).ToArray();
        var after = (query.IsSingleBranch ? sessionRows : branches).Select((x,i)=>(scope[i],x.GetProperty("totals").GetProperty("valueAfter").GetDecimal())).ToArray();
        if(format == "excel"){
            using var book = new XLWorkbook();
            var totals=result.GetProperty("totals"); var categoriesJson=result.GetProperty("categories");
            decimal V(string key)=>totals.GetProperty(key).GetDecimal();
            var cleanNote=$"{query.Year} | {ScopeType(query,ar)} | {LocationNote(names,ar)}";
            if(query.CombineTypes) cleanNote+=" | "+CombinedNotice(ar);
            var totalHeaders=TotalHeaders(ar);
            var info=sessionInfo.Where(x=>x.Label!=T("Status",ar) && x.Label!=(ar?"عدد الجلسات المحتسبة":"Included sessions")).ToArray();
            var summaryName=ar?"الملخص":"Summary";
            var summary=BrandedExcelSheet(book,summaryName,title,ar,3,cleanNote);
            void Section(int row,string text){
                var range=summary.Range(row,1,row,3); range.Merge(); summary.Cell(row,1).Value=text;
                range.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); range.Style.Font.Bold=true; ExcelGrid(range); summary.Row(row).Height=27;
            }
            void SummaryMetric(int row,string label,decimal? value,bool percent=false){
                var labels=summary.Range(row,1,row,2); labels.Merge(); summary.Cell(row,1).Value=label;
                summary.Cell(row,3).Value=XLCellValue.FromObject(value.HasValue ? (object)value.Value : "—"); summary.Cell(row,3).Style.NumberFormat.Format=percent?"0.##%":SignedExcelFormat(value ?? 0m,AmountDirection(label,ar));
                summary.Range(row,1,row,3).Style.Font.Bold=true; summary.Row(row).Height=27; ExcelGrid(labels); ExcelGrid(summary.Range(row,3,row,3));
            }
            Section(11,T("Executive",ar));
            summary.Range(12,1,15,3).Merge(); summary.Cell(12,1).Value=ConsolidatedExecutive(result,ar);
            summary.Range(12,1,15,3).Style.Alignment.WrapText=true; summary.Range(12,1,15,3).Style.Font.Bold=true; summary.Rows(12,15).Height=36;
            Section(17,T("Summary",ar));
            var match=categoriesJson.GetProperty("match").GetProperty("count").GetDecimal();
            SummaryMetric(18,T("TotalItems",ar),V("count")); SummaryMetric(19,T("Match",ar),match); SummaryMetric(20,T("Unmatched",ar),V("count")-match);
            Section(22,T("Quantity",ar));
            ExcelQuantitySummary(summary,23,1,1,V("quantityBefore"),V("quantityAfter"),V("quantityIncrease"),V("quantityDecrease"),V("quantityAfter")-V("quantityBefore"),ar);
            Section(30,T("Financial",ar));
            SummaryMetric(31,T("ValueBefore",ar),V("valueBefore")); SummaryMetric(32,T("ValueAfter",ar),V("valueAfter"));
            SummaryMetric(33,T("PositiveValue",ar),V("valueIncrease")); SummaryMetric(34,T("NegativeValue",ar),V("valueDecrease"));
            SummaryMetric(35,T("Difference",ar),V("valueDifference")); SummaryMetric(36,T("DifferencePercent",ar),Ratio(V("valueDifference"),V("valueBefore")),true);
            SummaryMetric(37,ar?"مجموع أسعار المستهلك قبل":"Sum of consumer prices before",V("priceSumBefore"));
            SummaryMetric(38,ar?"مجموع أسعار المستهلك بعد":"Sum of consumer prices after",V("priceSumAfter"));
            summary.PageSetup.PageOrientation=XLPageOrientation.Landscape; summary.PageSetup.FitToPages(1,0);
            BrandedExcelData(book,T("SessionInfo",ar),title,ar,new[]{ar?"البيان":"Field",ar?"القيمة":"Value"},info.Select(x=>new object?[]{x.Label,x.Value}),cleanNote);
            if(query.CombineTypes) BrandedExcelData(book,ar?"نتائج حسب نوع الجرد":"Results by inventory type",title,ar,TypeSummaryHeaders(ar),TypeSummaryRows(result,ar),cleanNote);
            ExcelStatusData(book,title,ar,categoriesJson,StatusNumbers(totals),cleanNote,matchedCountOnly:true);
            BrandedExcelData(book,ar?"مؤشرات إضافية":"Additional indicators",title,ar,totalHeaders,new[]{"priceChanged","unitNotDefined","offsetting","doubled"}.Select(key=>ConsolidatedIndicatorRow(key,TotalCells(CategoryLabel(key,ar),categoriesJson.GetProperty(key)))),cleanNote+" | "+CountOnlyNote(ar),grouped:"indicator");
            BrandedExcelData(book,ar?"مقارنة المواقع":"Location comparison",compareTitle,ar,totalHeaders,comparison,cleanNote,grouped:"location");
            var indexes=new[]{0,1,2,4,5,6,7,8,11,12,13,14,15};
            var sortedSessions=sessionRows.OrderBy(x=>x.GetProperty("branchId").GetInt32()).ThenBy(x=>x.GetProperty("storeId").GetInt32()).ThenBy(x=>x.GetProperty("inventoryDate").GetDateTime())
                .Select(x=>new object?[]{ReadName(x,"branchName",ar),ReadName(x,"storeName",ar),x.GetProperty("inventoryDate").GetDateTime().ToString("dd-MM-yyyy",CultureInfo.InvariantCulture),null}.Concat(TotalCells("",x.GetProperty("totals")).Skip(1)).ToArray());
            var sessionTotals=new object?[]{ar?"الإجمالي":"Total",null,null,null}.Concat(TotalCells("",totals).Skip(1)).ToArray();
            BrandedExcelData(book,ar?"الجلسات المحتسبة":"Included sessions",sessionsTitle,ar,PickHeaders(sessionHeaders,indexes),PickRows(sortedSessions.Append(sessionTotals),indexes),cleanNote,grouped:"sessions");
            ExcelScopeStates(book,title,ar,stateRows);
            var charts=book.Worksheets.Add(T("Charts",ar)); charts.RightToLeft=ar; charts.ShowGridLines=false; charts.Style.Font.FontName="Cairo";
            charts.Column(1).Width=45; charts.Columns(2,3).Width=25; charts.Columns(4,10).Width=13;
            ExcelLocationHeader(charts,cleanNote);
            var chartRow=11; var ranges=new List<(int Start,int End,string Title)>();
            ExcelBars(charts,ref chartRow,ranges,T("Quantity",ar),new[]{(T("QuantityIncrease",ar),Math.Abs(V("quantityIncrease"))),(T("QuantityDecrease",ar),Math.Abs(V("quantityDecrease")))});
            ExcelBars(charts,ref chartRow,ranges,T("Financial",ar),new[]{(T("PositiveValue",ar),Math.Abs(V("valueIncrease"))),(T("NegativeValue",ar),Math.Abs(V("valueDecrease")))});
            ExcelLocationComparison(charts,ref chartRow,ranges,before,after,ar);
            foreach(var sheet in book.Worksheets){var used=sheet.RangeUsed(); if(used!=null){used.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Center; used.Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;}}
            using var stream = new MemoryStream(); InventoryPrintExcel.Apply(book);book.SaveAs(stream); if(ranges.Count>0) AddNativeCharts(stream,charts.Name,ranges,ar,new[]{0,1},ranges.Count==3?2:-1); return stream.ToArray();
        }
        return RenderConsolidatedPdf(query,result,ar,title,names);
    }
    // Same complete PDF renderer used by the API and the isolated regression tests.
    private static byte[] RenderConsolidatedPdf(GetConsolidatedDashboardQuery query,JsonElement result,bool ar,string title,(string Branch,string Store) names){
        var sessionRows = result.GetProperty("sessions").EnumerateArray().ToArray();
        var stateRows=ScopeStateRows(sessionRows,ar);
        var branches = result.GetProperty("branches").EnumerateArray().ToArray();
        var scope = query.IsSingleBranch ? sessionRows.Select(x => ReadName(x,"storeName",ar)).ToArray() : branches.Select(x => ReadName(x,"branchName",ar)).ToArray();
        var comparison = (query.IsSingleBranch ? sessionRows : branches).Select((x,i) => TotalCells(scope[i],x.GetProperty("totals"))).Append(TotalCells(ar?"الإجمالي":"Total",result.GetProperty("totals"))).ToArray();
        var dates = sessionRows.Select(x => x.GetProperty("inventoryDate").GetDateTime().Date).OrderBy(x => x).ToArray();
        var dateRange = dates.Length == 0 ? "—" : dates[0] == dates[^1] ? Date(dates[0]) : $"{Date(dates[0])} — {Date(dates[^1])}";
        var sessionInfo = new (string Label,string Value)[]{
            (T("Status",ar),sessionRows.Length == 0 ? T("NoData",ar) : Label("Completed",ar)),
            (T("InventoryType",ar),ScopeType(query,ar)),
            (ar ? "السنة" : "Year",query.Year.ToString(NumberCulture)),
            (T("InventoryDate",ar),dateRange),
            (T("Branch",ar),names.Branch),(T("Store",ar),names.Store),
            (ar ? "عدد الجلسات المحتسبة" : "Included sessions",N(sessionRows.Length)),
            (ar ? "عدد الفروع المحتسبة" : "Included branches",N(branches.Length))
        };
        var sessionHeaders = new[]{T("Branch",ar),T("Store",ar),T("InventoryDate",ar),T("SessionNumber",ar)}.Concat(TotalHeaders(ar).Skip(1)).ToArray();
        var compareTitle = ar ? "مقارنة الفروع والمستودعات" : "Location comparison";
        var sessionsTitle = ar ? "الجلسات المحتسبة" : "Included sessions";
        var before = (query.IsSingleBranch ? sessionRows : branches).Select((x,i)=>(scope[i],x.GetProperty("totals").GetProperty("valueBefore").GetDecimal())).ToArray();
        var after = (query.IsSingleBranch ? sessionRows : branches).Select((x,i)=>(scope[i],x.GetProperty("totals").GetProperty("valueAfter").GetDecimal())).ToArray();
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();
        return Document.Create(root => root.Page(page => {
            page.Size(PageSizes.A3.Landscape()); page.Margin(30); if(ar) page.ContentFromRightToLeft();
            page.DefaultTextStyle(x => x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(15).FontColor(Colors.Black).Bold());
            InventoryPdfLayout.Frame(page);
            page.Header().Column(h => InventoryPdfLayout.Header(h,Logo(true),title,InventoryPdfLayout.BranchHeading(names.Branch,ar),highlight:true));
            page.Content().Column(c => {
                var totals = result.GetProperty("totals");
                var categoriesJson = result.GetProperty("categories");
                var info = sessionInfo.Where(x=>x.Label!=T("Status",ar) && x.Label!=(ar?"عدد الجلسات المحتسبة":"Included sessions"))
                    .Select(x=>x.Label==T("InventoryDate",ar) ? (x.Label,x.Value.Replace('/', '-')) : x).ToArray();
                InventoryPdfLayout.InventoryInfo(c,ar?"معلومات الجرد":"Inventory information",true,info);
                if(query.CombineTypes) c.Item().PaddingVertical(4).Text(CombinedNotice(ar)).FontSize(14).Bold();
                 PdfScopeStates(c,ar,stateRows,highlight:true);
                PdfBlock(c,T("Executive",ar),ar,block=>PdfExecutiveHighlight(block,result,ar));
                PdfConsolidatedSummary(c,totals,categoriesJson,ar);
                if(query.CombineTypes) PdfData(c,ar?"نتائج حسب نوع الجرد":"Results by inventory type",TypeSummaryHeaders(ar),TypeSummaryRows(result,ar),ar,newPage:false);
                PdfLocationChart(c,before,after,ar);
                PdfDifferenceCharts(c,totals,(query.IsSingleBranch ? sessionRows : branches).Select((x,i)=>(scope[i],x.GetProperty("totals"))).ToArray(),query.IsSingleBranch,ar);
                PdfStatusTable(c,categoriesJson,StatusNumbers(totals),ar,newPage:true,detailed:true,matchedCountOnly:true);
                PdfConsolidatedIndicators(c,categoriesJson,ar);
                PdfData(c,compareTitle,TotalHeaders(ar),comparison,ar,newPage:false,grouped:"location");
                var indexes = new[]{0,1,2,4,5,6,7,8,11,12,13,14,15};
                var sortedSessions = sessionRows.OrderBy(x=>x.GetProperty("branchId").GetInt32()).ThenBy(x=>x.GetProperty("storeId").GetInt32()).ThenBy(x=>x.GetProperty("inventoryDate").GetDateTime())
                    .Select(x=>new object?[]{ReadName(x,"branchName",ar),ReadName(x,"storeName",ar),x.GetProperty("inventoryDate").GetDateTime().ToString("dd-MM-yyyy",CultureInfo.InvariantCulture),null}.Concat(TotalCells("",x.GetProperty("totals")).Skip(1)).ToArray());
                var sessionTotals = new object?[]{ar?"الإجمالي":"Total",null,null,null}.Concat(TotalCells("",totals).Skip(1)).ToArray();
                PdfData(c,sessionsTitle,PickHeaders(sessionHeaders,indexes),PickRows(sortedSessions.Append(sessionTotals),indexes),ar,newPage:false,grouped:"sessions");

            });
            ReportFooter(page.Footer(),ar);
        })).GeneratePdf();
    }
    public async Task<byte[]> ExportExcelAsync(int sessionId,string language,CancellationToken cancellationToken)
    {
        var d = await _sender.Send(new GetInventoryDashboardQuery(sessionId),cancellationToken);
        var ar = Ar(language);
        var names = await Names(sessionId,ar,cancellationToken);
        var pairs = await LoadPairs(sessionId,cancellationToken);
        var details = await LoadDetails(sessionId,cancellationToken);
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(ar ? "لوحة المعلومات" : "Dashboard");
        ws.RightToLeft = ar;
        ws.Style.Font.FontName = "Cairo";
        ws.Style.Font.FontSize = 14; ws.Style.Font.Bold = true;
        ws.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.ShowGridLines = false;
        ws.Column("A").Width = 3;
        ws.Column("B").Width = 31;
        ws.Column("C").Width = 28;
        ws.Column("D").Width = 4;
        ws.Column("E").Width = 31;
        ws.Column("F").Width = 31;
        ws.Column("G").Width = 25;
        ws.Column("H").Width = 3;
        ws.Rows(1,8).Height = 27;
        using var logoStream = new MemoryStream(Logo());
        var logoWidths=Enumerable.Range(2,6).Select(i=>(int)Math.Round(ws.Column(i).Width*7+5)).ToArray();
        var logoWidth=Math.Min(1000,logoWidths.Sum()-16);
        var logoOffset=(logoWidths.Sum()-logoWidth)/2; var logoAnchor=2;
        foreach(var pixels in logoWidths){if(logoOffset<pixels)break;logoOffset-=pixels;logoAnchor++;}
        ws.AddPicture(logoStream).MoveTo(ws.Cell(1,logoAnchor),logoOffset,4).WithSize(logoWidth,(int)Math.Round(logoWidth*477d/1774d));
        ws.Range("B10:G11").Merge();
        var title = ws.Cell("B10");
        title.Value = InventoryTitle(ar,d.Session.InventoryType,d.Session.InventoryDate.Year);
        title.Style.Fill.BackgroundColor = XLColor.FromHtml("#" + Pale);
        title.Style.Font.FontColor = XLColor.Black;
        title.Style.Font.Bold = true;
        title.Style.Font.FontSize = 19;
        title.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Rows(10,11).Height = 23;
        ws.Range("B12:G12").Merge();
        ws.Cell("B12").Value = LocationNote(names,ar);
        ws.Range("B12:G12").Style.Alignment.WrapText = true;
        ws.Range("B12:G12").Style.Font.Bold = true;
        ws.Cell("B12").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell("B12").Style.Font.FontColor = XLColor.FromHtml("#" + Blue);
        ws.Row(12).Height = 40;

        ExcelSection(ws,14,T("SessionInfo",ar));
        ExcelPair(ws,16,T("InventoryType",ar),Label(d.Session.InventoryType,ar),T("InventoryDate",ar),Date(d.Session.InventoryDate));
        ExcelPair(ws,17,T("Branch",ar),names.Branch,T("Store",ar),names.Store);
        if(HasDataNotice(d.Session.DataState)){
            var notice=ws.Range("B18:G19"); notice.Merge(); ws.Cell("B18").Value=DataStateTitle(ar)+": "+DataStateText(d.Session.DataState,ar);
            notice.Style.Alignment.WrapText=true; notice.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); notice.Style.Font.Bold=true; ws.Rows(18,19).Height=24;
        } else { ws.Rows(18,19).Height=4; }

        ExcelSection(ws,20,T("Summary",ar));
        ExcelPair(ws,21,T("TotalItems",ar),d.Summary.TotalItems,T("Match",ar),d.Summary.Match);
        ExcelPair(ws,22,T("Increase",ar),d.Summary.Increase,T("Decrease",ar),d.Summary.Decrease);
        ExcelPair(ws,23,T("NewlyCounted",ar),d.Summary.NewlyCounted,T("FullyDepleted",ar),d.Summary.FullyDepleted);
        ExcelPair(ws,24,T("PriceChanged",ar),d.Summary.PriceChanged,T("UnitNotDefined",ar),d.Summary.UnitNotDefined);

        ExcelSection(ws,26,T("Quantity",ar));
        ExcelQuantitySummary(ws,27,2,2,d.InventoryQuantity.TotalQuantityBefore,d.InventoryQuantity.TotalQuantityAfter,d.InventoryQuantity.QuantityIncrease,d.InventoryQuantity.QuantityDecrease,d.InventoryQuantity.QuantityDifference,ar);
        ExcelSection(ws,34,T("Financial",ar));
        ExcelPair(ws,35,T("ValueBefore",ar),d.Financial.TotalValueBefore,T("ValueAfter",ar),d.Financial.TotalValueAfter);
        ExcelPair(ws,36,T("PositiveValue",ar),details.Sum(x=>Math.Max(0m,x.ValueDelta)),T("NegativeValue",ar),details.Sum(x=>Math.Abs(Math.Min(0m,x.ValueDelta))));
        ExcelPair(ws,37,T("Difference",ar),d.Financial.TotalDifference,T("DifferencePercent",ar),d.Financial.TotalValueBefore == 0m ? (decimal?)null : d.Financial.DifferencePercentage/100m);
        ws.Cell("C36").Style.NumberFormat.Format=SignedExcelFormat(details.Sum(x=>Math.Max(0m,x.ValueDelta)),1);
        ws.Cell("F36").Style.NumberFormat.Format=SignedExcelFormat(details.Sum(x=>Math.Abs(Math.Min(0m,x.ValueDelta))),-1);
        ws.Cell("C37").Style.NumberFormat.Format=SignedExcelFormat(d.Financial.TotalDifference,0);
        ws.Cell("F37").Style.NumberFormat.Format="+0.##%;-0.##%;0%";
        ExcelDifference(ws,"C37",d.Financial.TotalDifference);
        ExcelDifference(ws,"F37",d.Financial.DifferencePercentage);
        var row=39;
        row += 2;
        ExcelSection(ws,row++,T("Attention",ar));
        ExcelPair(ws,row++,T("Total",ar),d.Attention.Total,T("NewlyCounted",ar),d.Attention.NewlyCounted);
        ExcelPair(ws,row++,T("FullyDepleted",ar),d.Attention.FullyDepleted,T("PriceChanged",ar),d.Attention.PriceChanged);
        ExcelPair(ws,row++,T("UnitNotDefined",ar),d.Attention.UnitNotDefined,T("Doubled",ar),d.Attention.Doubled);
        ExcelPair(ws,row++,T("PotentialMatches",ar),d.Attention.Offsetting,null,null);
        ws.Range($"B{row}:G{row}").Merge();
        ws.Cell(row,2).Value = T("AttentionNote",ar);
        ws.Cell(row,2).Style.Font.Italic = false;
        ws.Cell(row,2).Style.Font.Bold = true;
        ws.Range($"B{row}:G{row}").Style.Fill.BackgroundColor = XLColor.FromHtml(InventoryPdfLayout.HighlightGreen);
        ws.Cell(row,2).Style.Font.FontColor = XLColor.Black;
        row += 2;

        ExcelSection(ws,row++,T("TopDifferences",ar));
        ExcelTableHeader(ws,row++,T("ItemCode",ar),T("ItemName",ar),T("ValueDifference",ar));
        if(d.TopValueDifferences.Count == 0) ExcelTableRow(ws,row++,T("NoData",ar),"","");
        foreach(var item in d.TopValueDifferences)
        {
            ExcelTableRow(ws,row,item.ItemCode,item.ItemName,item.ValueDifference);
            ws.Cell(row,2).Style.NumberFormat.Format = "@";
            ExcelDifference(ws,$"G{row}",item.ValueDifference);
            row++;
        }
        row += 2;
        ws.Range($"B{row}:G{row}").Merge();
        ws.Cell(row,2).Value = $"{T("Generated",ar)}: {DateTime.Now:dd/MM/yyyy HH:mm}";
        ws.Cell(row,2).Style.Font.FontColor = XLColor.Black;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1,0);

        ExcelSection(ws, row += 2,T("Executive",ar));
        ExcelPair(ws,++row,T("Unmatched",ar),d.Summary.TotalItems-d.Summary.Match,T("QuantityPercent",ar),Ratio(d.InventoryQuantity.QuantityDifference,d.InventoryQuantity.TotalQuantityBefore));
        ws.Cell(row,6).Style.NumberFormat.Format = "0.00%";
        ExcelPair(ws,++row,T("PositiveValue",ar),details.Sum(x => Math.Max(0m,x.ValueDelta)),T("NegativeValue",ar),details.Sum(x => Math.Min(0m,x.ValueDelta)));
        ws.Range(row+1,2,row+3,7).Merge();
        ws.Cell(row+1,2).Value = ExecutiveText(ar,d.Summary.TotalItems,d.Summary.Match,d.InventoryQuantity.QuantityIncrease,d.InventoryQuantity.QuantityDecrease,d.InventoryQuantity.QuantityDifference,details.Sum(x=>Math.Max(0m,x.ValueDelta)),details.Sum(x=>Math.Abs(Math.Min(0m,x.ValueDelta))),d.Financial.TotalDifference,d.Financial.TotalValueBefore == 0m ? (decimal?)null : d.Financial.DifferencePercentage);
        ws.Cell(row+1,2).Style.Alignment.WrapText = true;
        ws.Rows(row+1,row+3).Height = 38;
        row += 3;
        ws.PageSetup.PrintAreas.Add($"B1:G{row}");
        ExcelStatusData(workbook,InventoryTitle(ar,d.Session.InventoryType,d.Session.InventoryDate.Year),ar,Json(d.CategoryTotals!),new decimal[]{details.Count,details.Sum(x=>x.Before??0m),details.Sum(x=>x.After??0m),details.Sum(x=>x.BeforePrice??0m),details.Sum(x=>x.AfterPrice??0m),details.Sum(x=>x.BeforeValue??0m),details.Sum(x=>x.AfterValue??0m)},LocationNote(names,ar));
        BrandedExcelData(workbook,ar?"مؤشرات إضافية":"Additional indicators",InventoryTitle(ar,d.Session.InventoryType,d.Session.InventoryDate.Year),ar,TotalHeaders(ar),new[]{"priceChanged","unitNotDefined","offsetting","doubled"}.Select(key=>TotalCells(CategoryLabel(key,ar),Json(d.CategoryTotals!).GetProperty(key))),LocationNote(names,ar),grouped:"indicator");
        var charts = workbook.Worksheets.Add(T("Charts",ar));
        charts.RightToLeft = ar; charts.ShowGridLines = false; charts.Style.Font.FontName="Cairo";
        charts.Column(1).Width = 42; charts.Column(2).Width = 24; charts.Columns(3,8).Width = 13;
        ExcelLocationHeader(charts,LocationNote(names,ar));
        var chartRow = 11;
        var chartRanges = new List<(int Start,int End,string Title)>();
        ExcelBars(charts,ref chartRow,chartRanges,T("Statuses",ar),d.Statuses.Select(x => (StatusLabel(x.Status,ar),(decimal)x.Count)).ToArray());
        ExcelBars(charts,ref chartRow,chartRanges,T("Quantity",ar),new[]{(T("QuantityBefore",ar),d.InventoryQuantity.TotalQuantityBefore),(T("QuantityAfter",ar),d.InventoryQuantity.TotalQuantityAfter),(T("QuantityIncrease",ar),d.InventoryQuantity.QuantityIncrease),(T("QuantityDecrease",ar),d.InventoryQuantity.QuantityDecrease)});
        ExcelBars(charts,ref chartRow,chartRanges,T("Financial",ar),new[]{(T("ValueBefore",ar),d.Financial.TotalValueBefore),(T("ValueAfter",ar),d.Financial.TotalValueAfter),(T("PositiveValue",ar),details.Sum(x => Math.Max(0m,x.ValueDelta))),(T("NegativeValue",ar),details.Sum(x => Math.Min(0m,x.ValueDelta)))});
        ExcelBars(charts,ref chartRow,chartRanges,ar?"فروقات الكميات":"Quantity differences",new[]{(T("QuantityIncrease",ar),Math.Abs(d.InventoryQuantity.QuantityIncrease)),(T("QuantityDecrease",ar),Math.Abs(d.InventoryQuantity.QuantityDecrease))});
        ExcelBars(charts,ref chartRow,chartRanges,ar?"الفروقات المالية":"Financial differences",new[]{(T("PositiveValue",ar),details.Sum(x=>Math.Max(0m,x.ValueDelta))),(T("NegativeValue",ar),details.Sum(x=>Math.Abs(Math.Min(0m,x.ValueDelta))))});
        foreach(var section in DetailSections(details)){
            var sectionTitle=T(section.Key,ar);
            BrandedExcelData(workbook,sectionTitle.Length>31?sectionTitle[..31]:sectionTitle,sectionTitle,ar,DetailHeaders(ar),section.Rows.Select(x=>DetailCells(x,ar)),LocationNote(names,ar),true);
        }
        var pairTitle=T("PotentialMatches",ar);
        BrandedExcelData(workbook,pairTitle.Length>31?pairTitle[..31]:pairTitle,pairTitle,ar,PairHeaders(ar),pairs.Select(x=>PairCells(x,ar)),LocationNote(names,ar)+" | "+T("PotentialNote",ar),true);
        foreach(var sheet in workbook.Worksheets){
            var used = sheet.RangeUsed();
            if(used != null){used.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center; used.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;}
        }
        using var stream = new MemoryStream();
        InventoryPrintExcel.Apply(workbook);workbook.SaveAs(stream);
        AddNativeCharts(stream,charts.Name,chartRanges,ar,new[]{0,3,4});
        return stream.ToArray();
    }

    private static void ExcelSection(IXLWorksheet ws,int row,string title)
    {
        var range = ws.Range(row,2,row,7);
        range.Merge();
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#" + Pale);
        range.Style.Font.FontColor = XLColor.Black;
        range.Style.Font.Bold = true;
        range.Style.Font.FontSize = 14;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Cell(row,2).Value = title;
        ws.Row(row).Height = 28;
    }
    private static void ExcelPair(IXLWorksheet ws,int row,string label1,object? value1,string? label2,object? value2)
    {
        ExcelLabel(ws,row,2,label1);
        ExcelValue(ws,row,3,value1);
        if(label2 != null)
        {
            ExcelLabel(ws,row,5,label2);
            ExcelValue(ws,row,6,value2);
        }
        ws.Row(row).Height = Math.Max(ws.Row(row).Height,42);
    }
    private static void ExcelLabel(IXLWorksheet ws,int row,int col,string text)
    {
        var cell = ws.Cell(row,col);
        cell.Value = text;
        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#" + Light);
        cell.Style.Font.Bold = true;
        cell.Style.Font.FontColor = XLColor.FromHtml("#" + Navy);
        cell.Style.Alignment.WrapText = true;
    }
    private static void ExcelValue(IXLWorksheet ws,int row,int col,object? value)
    {
        var cell = ws.Cell(row,col);
        if(col == 6) ws.Range(row,6,row,7).Merge();
        cell.Value = XLCellValue.FromObject(value ?? "—");
        cell.Style.Alignment.WrapText = true;
        if(value is int || value is decimal || value is long)
        {
            cell.Style.NumberFormat.Format = ExcelNumberFormat(Convert.ToDecimal(value,CultureInfo.InvariantCulture));
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
    }
    private static void ExcelDifference(IXLWorksheet ws,string address,decimal value)
    {
        ws.Cell(address).Style.Font.Bold = true;
        ws.Cell(address).Style.Font.FontColor = XLColor.Black;
        ws.Cell(address).Style.Fill.BackgroundColor = XLColor.FromHtml(value<0?"#FFD2D2":value>0?"#C7EAD1":InventoryPdfLayout.HighlightYellow);
    }
    private static void ExcelTableHeader(IXLWorksheet ws,int row,string a,string b,string c)
    {
        ws.Range(row,2,row,4).Merge();
        ws.Range(row,5,row,6).Merge();
        ws.Cell(row,2).Value = a;
        ws.Cell(row,5).Value = b;
        ws.Cell(row,7).Value = c;
        var range = ws.Range(row,2,row,7);
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#" + Blue);
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Font.Bold = true;
        ws.Row(row).Height = 27;
    }
    private static void ExcelTableRow(IXLWorksheet ws,int row,object? a,object? b,object? c)
    {
        ws.Range(row,2,row,4).Merge();
        ws.Range(row,5,row,6).Merge();
        ws.Cell(row,2).Value = XLCellValue.FromObject(a ?? "");
        ws.Cell(row,5).Value = XLCellValue.FromObject(b ?? "");
        ws.Cell(row,7).Value = XLCellValue.FromObject(c ?? "");
        if(row % 2 == 0) ws.Range(row,2,row,7).Style.Fill.BackgroundColor = XLColor.FromHtml("#" + Light);
        ws.Range(row,2,row,7).Style.Alignment.WrapText = true;
        ws.Row(row).Height = 26;
        if(b is int || b is decimal) ws.Cell(row,5).Style.NumberFormat.Format = "#,##0.##";
        if(c is decimal number) ws.Cell(row,7).Style.NumberFormat.Format = ExcelNumberFormat(number);
    }

    public async Task<byte[]> ExportPdfAsync(int sessionId,string language,CancellationToken cancellationToken)
    {
        var d = await _sender.Send(new GetInventoryDashboardQuery(sessionId),cancellationToken);
        var ar = Ar(language);
        var names = await Names(sessionId,ar,cancellationToken);
        var pairs = await LoadPairs(sessionId,cancellationToken);
        var details = await LoadDetails(sessionId,cancellationToken);
        return RenderIndividualPdf(d, ar, names, pairs, details);
    }

    private static byte[] RenderIndividualPdf(
        GetInventoryDashboardResponse d, bool ar, (string Branch, string Store) names,
        List<PotentialMatchPair> pairs, List<Detail> details)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();
        var document = Document.Create(root =>
        {
            root.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                page.Margin(30);
                if(ar) page.ContentFromRightToLeft();
                page.DefaultTextStyle(x => x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(15).FontColor(Colors.Black).Bold());
                InventoryPdfLayout.Frame(page);
                page.Header().Column(h => InventoryPdfLayout.Header(h,Logo(true),
                    InventoryTitle(ar,d.Session.InventoryType,d.Session.InventoryDate.Year),InventoryPdfLayout.BranchHeading(names.Branch,ar)));
                page.Content().Column(c =>
                {
                    InventoryPdfLayout.InventoryInfo(c,ar?"معلومات الجرد":"Inventory information",
                        (T("InventoryType",ar),Label(d.Session.InventoryType,ar)),(T("InventoryDate",ar),Date(d.Session.InventoryDate)),
                        (T("Branch",ar),names.Branch),(T("Store",ar),names.Store));
                    if(HasDataNotice(d.Session.DataState)) c.Item().PaddingVertical(5).Text(t=>t.Span(DataStateTitle(ar)+": "+DataStateText(d.Session.DataState,ar)).FontSize(15).Bold().FontColor(Colors.Black).BackgroundColor(InventoryPdfLayout.HighlightGreen));
                    PdfBlock(c,T("Executive",ar),ar,block=>PdfExecutiveHighlight(block,ExecutiveText(ar,d.Summary.TotalItems,d.Summary.Match,d.InventoryQuantity.QuantityIncrease,d.InventoryQuantity.QuantityDecrease,d.InventoryQuantity.QuantityDifference,details.Sum(x=>Math.Max(0m,x.ValueDelta)),details.Sum(x=>Math.Abs(Math.Min(0m,x.ValueDelta))),d.Financial.TotalDifference,d.Financial.TotalValueBefore == 0m ? (decimal?)null : d.Financial.DifferencePercentage),d.Financial.TotalDifference,ar));
                    PdfTitledPairs(c,T("Summary",ar),ar,
                        (T("TotalItems",ar),N(d.Summary.TotalItems)),(T("Match",ar),N(d.Summary.Match)),
                        (T("Increase",ar),N(d.Summary.Increase)),(T("Decrease",ar),N(d.Summary.Decrease)),
                        (T("NewlyCounted",ar),N(d.Summary.NewlyCounted)),(T("FullyDepleted",ar),N(d.Summary.FullyDepleted)),
                        (T("PriceChanged",ar),N(d.Summary.PriceChanged)),(T("UnitNotDefined",ar),N(d.Summary.UnitNotDefined)));
                    PdfQuantitySummary(c,d.InventoryQuantity,ar);
                    PdfTitledPairs(c,T("Financial",ar),ar,
                        (T("ValueBefore",ar),N(d.Financial.TotalValueBefore)),
                        (T("ValueAfter",ar),N(d.Financial.TotalValueAfter)),
                        (T("Difference",ar),SignedAmount(d.Financial.TotalDifference)),
                        (T("DifferencePercent",ar),d.Financial.TotalValueBefore == 0m ? "—" : P(d.Financial.DifferencePercentage)));

                    PdfTitledPairs(c,T("Analysis",ar),ar,(T("Unmatched",ar),N(d.Summary.TotalItems-d.Summary.Match)),(T("QuantityPercent",ar),PercentOrDash(Ratio(d.InventoryQuantity.QuantityDifference,d.InventoryQuantity.TotalQuantityBefore)*100m)),(T("PositiveValue",ar),DirectionalAmount(details.Sum(x => Math.Max(0m,x.ValueDelta)),1)),(T("NegativeValue",ar),DirectionalAmount(details.Sum(x => Math.Min(0m,x.ValueDelta)),-1)));
                    PdfStatusTable(c,Json(d.CategoryTotals!),new decimal[]{
                        details.Count,details.Sum(x=>x.Before??0m),details.Sum(x=>x.After??0m),
                        details.Sum(x=>x.BeforePrice??0m),details.Sum(x=>x.AfterPrice??0m),
                        details.Sum(x=>x.BeforeValue??0m),details.Sum(x=>x.AfterValue??0m)
                    },ar,newPage:true);
                    PdfData(c,ar?"مؤشرات إضافية":"Additional indicators",IndicatorHeaders(ar),new[]{"priceChanged","unitNotDefined","offsetting","doubled"}.Select(key=>IndicatorCells(key,ar,Json(d.CategoryTotals!).GetProperty(key))),ar,grouped:"indicatorCounts");
                    PdfTitledPairs(c,T("Attention",ar),ar,
                        (T("Total",ar),N(d.Attention.Total)),(T("NewlyCounted",ar),N(d.Attention.NewlyCounted)),
                        (T("FullyDepleted",ar),N(d.Attention.FullyDepleted)),(T("PriceChanged",ar),N(d.Attention.PriceChanged)),
                        (T("UnitNotDefined",ar),N(d.Attention.UnitNotDefined)),(T("Doubled",ar),N(d.Attention.Doubled)),(T("PotentialMatches",ar),N(d.Attention.Offsetting)));
                    c.Item().PaddingTop(4).Background(InventoryPdfLayout.HighlightGreen).Padding(5).Text(T("AttentionNote",ar)).Bold().FontSize(15).FontColor(Colors.Black);
                    PdfThreeColumn(c,T("TopDifferences",ar),ar,T("ItemCode",ar),T("ItemName",ar),T("ValueDifference",ar),
                        d.TopValueDifferences.Select(x => (x.ItemCode,x.ItemName,SignedAmount(x.ValueDifference))).ToList());
                    c.Item().PageBreak();
                    PdfBars(c,T("Statuses",ar),d.Statuses.Select(x => (StatusLabel(x.Status,ar),(decimal)x.Count)).ToArray(),ar);
                    PdfBars(c,T("Quantity",ar),new[]{(T("QuantityBefore",ar),d.InventoryQuantity.TotalQuantityBefore),(T("QuantityAfter",ar),d.InventoryQuantity.TotalQuantityAfter),(T("QuantityIncrease",ar),d.InventoryQuantity.QuantityIncrease),(T("QuantityDecrease",ar),d.InventoryQuantity.QuantityDecrease)},ar);
                    PdfBars(c,T("Financial",ar),new[]{(T("ValueBefore",ar),d.Financial.TotalValueBefore),(T("ValueAfter",ar),d.Financial.TotalValueAfter),(T("PositiveValue",ar),details.Sum(x => Math.Max(0m,x.ValueDelta))),(T("NegativeValue",ar),details.Sum(x => Math.Min(0m,x.ValueDelta)))},ar);
                    foreach(var section in DetailSections(details)) PdfData(c,T(section.Key,ar),DetailHeaders(ar),section.Rows.Select(x => DetailCells(x,ar)),ar);
                    PdfData(c,T("PotentialMatches",ar),PairHeaders(ar),pairs.Select(x => PairCells(x,ar)),ar,$"{T("PairCount",ar)}: {pairs.Count} | {T("Tolerance",ar)}: 25% — {T("PotentialNote",ar)}");
                });
                ReportFooter(page.Footer(),ar);
            });
        });
        return document.GeneratePdf();
    }

    private static string DirectionText(bool ar,decimal value) => value > 0 ? (ar?"زيادة":"increase") : value < 0 ? (ar?"نقص":"decrease") : (ar?"لا فرق":"no change");
    private static string ExecutiveText(bool ar,int total,int match,decimal qtyUp,decimal qtyDown,decimal qtyNet,decimal valueUp,decimal valueDown,decimal valueNet,decimal? percent){
        var matchPercent = total == 0 ? "—" : P(100m*match/total);
        return ar
            ? $"شمل الجرد {N(total)} صنفاً، منها {N(match)} صنفاً متطابقاً ({matchPercent})، و{N(total-match)} غير متطابق. بلغت الزيادة بالكميات {DirectionalAmount(qtyUp,1)}، والنقص {DirectionalAmount(qtyDown,-1)}، وصافي الفرق: {DirectionText(ar,qtyNet)} ({DirectionalAmount(qtyNet,0)}). بلغت الفروقات المالية الموجبة {DirectionalAmount(valueUp,1)} د.ع، والسالبة {DirectionalAmount(valueDown,-1)} د.ع، وصافي الفرق المالي: {DirectionText(ar,valueNet)} ({DirectionalAmount(valueNet,0)} د.ع)، بنسبة {PercentOrDash(percent.HasValue ? Math.Abs(percent.Value) : (decimal?)null)}."
            : $"Inventory covered {N(total)} items: {N(match)} matched ({matchPercent}) and {N(total-match)} unmatched. Quantity increase: {DirectionalAmount(qtyUp,1)}; decrease: {DirectionalAmount(qtyDown,-1)}; net: {DirectionText(ar,qtyNet)} ({DirectionalAmount(qtyNet,0)}). Positive value differences: {DirectionalAmount(valueUp,1)} IQD; negative differences: {DirectionalAmount(valueDown,-1)} IQD; net: {DirectionText(ar,valueNet)} ({DirectionalAmount(valueNet,0)} IQD), {PercentOrDash(percent.HasValue ? Math.Abs(percent.Value) : (decimal?)null)}.";
    }
    private static string ConsolidatedExecutive(JsonElement result,bool ar){
        var totals=result.GetProperty("totals");
        decimal V(string key)=>totals.GetProperty(key).GetDecimal();
        var match=result.GetProperty("categories").GetProperty("match").GetProperty("count").GetInt32();
        return ExecutiveText(ar,(int)V("count"),match,V("quantityIncrease"),V("quantityDecrease"),V("quantityAfter")-V("quantityBefore"),V("valueIncrease"),V("valueDecrease"),V("valueDifference"),Ratio(V("valueDifference"),V("valueBefore"))*100m);
    }
    private static void PdfExecutiveHighlight(ColumnDescriptor c,JsonElement result,bool ar) => PdfExecutiveHighlight(c,ConsolidatedExecutive(result,ar),result.GetProperty("totals").GetProperty("valueDifference").GetDecimal(),ar);
    private static void PdfExecutiveHighlight(ColumnDescriptor c,string full,decimal value,bool ar){
        var target=DirectionText(ar,value)+" ("+SignedAmount(value)+(ar?" د.ع)":" IQD)");
        var index=full.LastIndexOf(target,StringComparison.Ordinal);
        c.Item().Padding(8).Text(t=>{
            if(index<0){t.Span(full).Bold();return;}
            t.Span(full[..index]).Bold();
            t.Span(target).Bold().BackgroundColor(InventoryPdfLayout.HighlightOrange);
            t.Span(full[(index+target.Length)..]).Bold();
        });
    }
    private static string[] IndicatorHeaders(bool ar) => new[]{ar?"المؤشر":"Indicator",ar?"عدد الأصناف":"Item count",ar?"عدد أصناف الزيادة":"Increased items",ar?"عدد أصناف النقص":"Decreased items"}.Concat(TotalHeaders(ar).Skip(2).Take(2)).Concat(TotalHeaders(ar).Skip(6)).ToArray();
    private static object?[] IndicatorCells(string key,bool ar,JsonElement data){
        var old=TotalCells(CategoryLabel(key,ar),data);
        var price=key=="priceChanged";
        return old.Take(2).Concat(new object?[]{data.GetProperty(price?"increasedPriceItemCount":"increasedItemCount").GetDecimal(),data.GetProperty(price?"decreasedPriceItemCount":"decreasedItemCount").GetDecimal()}).Concat(old.Skip(2).Take(2)).Concat(old.Skip(6)).ToArray();
    }
    private static void ExcelLocationHeader(IXLWorksheet ws,string note){
        ws.Rows(1,8).Height=27;
        var widths=Enumerable.Range(1,8).Select(i=>(int)Math.Round(ws.Column(i).Width*7+5)).ToArray();
        var width=Math.Min(1000,widths.Sum()-16); var offset=(widths.Sum()-width)/2; var anchor=1;
        foreach(var pixels in widths){if(offset<pixels)break;offset-=pixels;anchor++;}
        using var logo=new MemoryStream(Logo()); ws.AddPicture(logo).MoveTo(ws.Cell(1,anchor),offset,4).WithSize(width,(int)Math.Round(width*477d/1774d));
        var range=ws.Range(9,1,9,8); range.Merge(); ws.Cell(9,1).Value=note;
        range.Style.Alignment.Horizontal=XLAlignmentHorizontalValues.Center;
        range.Style.Alignment.Vertical=XLAlignmentVerticalValues.Center;
        range.Style.Alignment.WrapText=true; range.Style.Font.Bold=true;
        range.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); ws.Row(9).Height=34;
    }
    private static void ExcelBars(IXLWorksheet ws,ref int row,List<(int Start,int End,string Title)> ranges,string title,(string Label,decimal Value)[] data){
        ws.Range(row,1,row,2).Merge(); ws.Cell(row,1).Value=title;
        ws.Range(row,1,row,2).Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Navy);
        ws.Range(row,1,row,2).Style.Font.FontColor=XLColor.White; ws.Row(row++).Height=28;
        var start=row;
        foreach(var item in data){
            ws.Cell(row,1).Value=item.Label; ws.Cell(row,2).Value=item.Value;
            ws.Cell(row,2).Style.NumberFormat.Format="#,##0.##;(#,##0.##)";
            ws.Row(row++).Height=24;
        }
        if(row>start) ranges.Add((start,row-1,title));
        row=Math.Max(row+2,start+17);
    }
    private static string ChartColor(int index,int group,decimal value) => value<0 ? Red : group==0 ? new[]{Green,Red,"64748B","2563EB","D97706"}[index%5] : index==3 ? Red : index==0 ? "64748B" : Green;
    private static void ExcelLocationComparison(IXLWorksheet ws,ref int row,List<(int Start,int End,string Title)> ranges,(string Label,decimal Value)[] before,(string Label,decimal Value)[] after,bool ar){
        if(before.Length==0)return;
        if(before.Length!=after.Length || !before.Select(x=>x.Label).SequenceEqual(after.Select(x=>x.Label))) throw new InvalidOperationException("Location chart data mismatch");
        var title=ar?"مقارنة قيم المخزون قبل وبعد الجرد":"Inventory value before and after";
        ws.Cell(row,1).Value=ar?"الفرع / المستودع":"Location"; ws.Cell(row,2).Value=T("ValueBefore",ar); ws.Cell(row,3).Value=T("ValueAfter",ar);
        var head=ws.Range(row,1,row,3); head.Style.Font.Bold=true; head.Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Pale); ws.Row(row++).Height=30;
        var start=row;
        for(var i=0;i<before.Length;i++){
            ws.Cell(row,1).Value=before[i].Label; ws.Cell(row,2).Value=before[i].Value; ws.Cell(row,3).Value=after[i].Value;
            ws.Range(row,2,row,3).Style.NumberFormat.Format="#,##0.##"; ws.Row(row++).Height=24;
        }
        ExcelGrid(ws.Range(start-1,1,row-1,3)); ranges.Add((start,row-1,title)); row=Math.Max(row+2,start+17);
    }
    private static void AddNativeCharts(MemoryStream stream,string sheetName,List<(int Start,int End,string Title)> ranges,bool ar,int[]? donutGroups=null,int pairedGroup=-1){
        stream.Position=0;
        using var zip=new ZipArchive(stream,ZipArchiveMode.Update,true);
        XNamespace m="http://schemas.openxmlformats.org/spreadsheetml/2006/main", rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships", pr="http://schemas.openxmlformats.org/package/2006/relationships", ct="http://schemas.openxmlformats.org/package/2006/content-types", xdr="http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing", c="http://schemas.openxmlformats.org/drawingml/2006/chart", a="http://schemas.openxmlformats.org/drawingml/2006/main";
        XDocument Read(string path){using var input=zip.GetEntry(path)!.Open(); return XDocument.Load(input);}
        void Write(string path,XDocument doc){zip.GetEntry(path)?.Delete(); using var output=zip.CreateEntry(path).Open(); doc.Save(output);}
        XElement V(XNamespace ns,string name,object value)=>new(ns+name,new XAttribute("val",value));
        var book=Read("xl/workbook.xml");
        var id=(string)book.Descendants(m+"sheet").Single(x=>(string?)x.Attribute("name")==sheetName).Attribute(rel+"id")!;
        var target=(string)Read("xl/_rels/workbook.xml.rels").Root!.Elements(pr+"Relationship").Single(x=>(string?)x.Attribute("Id")==id).Attribute("Target")!;
        var sheetPath=target.StartsWith("/") ? target.TrimStart('/') : "xl/"+target;
        var sheet=Read(sheetPath);
        var sheetRels=sheetPath[..(sheetPath.LastIndexOf('/')+1)]+"_rels/"+sheetPath[(sheetPath.LastIndexOf('/')+1)..]+".rels";
        var sr=zip.GetEntry(sheetRels)==null ? new XDocument(new XElement(pr+"Relationships")) : Read(sheetRels);
        var types=Read("[Content_Types].xml");
        var drawingElement=sheet.Root!.Element(m+"drawing");
        string drawingPath;
        XElement drawing,dr;
        string drawingRels;
        if(drawingElement!=null){
            var existingId=(string)drawingElement.Attribute(rel+"id")!;
            var existingTarget=(string)sr.Root!.Elements(pr+"Relationship").Single(x=>(string?)x.Attribute("Id")==existingId).Attribute("Target")!;
            drawingPath=new Uri(new Uri("https://package.invalid/"+sheetPath),existingTarget).AbsolutePath.TrimStart('/');
            drawingRels=drawingPath[..(drawingPath.LastIndexOf('/')+1)]+"_rels/"+drawingPath[(drawingPath.LastIndexOf('/')+1)..]+".rels";
            drawing=Read(drawingPath).Root!;
            dr=zip.GetEntry(drawingRels)==null ? new XElement(pr+"Relationships") : Read(drawingRels).Root!;
        } else {
            drawingPath="xl/drawings/dashboardCharts.xml";
            drawingRels="xl/drawings/_rels/dashboardCharts.xml.rels";
            drawing=new XElement(xdr+"wsDr",new XAttribute(XNamespace.Xmlns+"r",rel));
            dr=new XElement(pr+"Relationships");
            var drawingId="rIdDashboardCharts";
            sr.Root!.Add(new XElement(pr+"Relationship",new XAttribute("Id",drawingId),new XAttribute("Type",rel.NamespaceName+"/drawing"),new XAttribute("Target","../drawings/dashboardCharts.xml")));
            drawingElement=new XElement(m+"drawing",new XAttribute(rel+"id",drawingId));
            var next=sheet.Root!.Elements().FirstOrDefault(x=>new[]{"legacyDrawing","legacyDrawingHF","picture","oleObjects","controls","webPublishItems","tableParts","extLst"}.Contains(x.Name.LocalName));
            if(next==null) sheet.Root.Add(drawingElement); else next.AddBeforeSelf(drawingElement);
            types.Root!.Add(new XElement(ct+"Override",new XAttribute("PartName","/"+drawingPath),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.drawing+xml")));
        }
        var maxDrawingId=drawing.Descendants(xdr+"cNvPr").Select(x=>(int?)x.Attribute("id")??0).DefaultIfEmpty(0).Max();
        var escaped="'"+sheetName.Replace("'","''")+"'!";
        for(var group=0;group<ranges.Count;group++){
            var range=ranges[group]; var n=group+1; var chartId="rIdDashboardChart"+n; var chartPath=$"xl/charts/dashboardChart{n}.xml";
            var donut=donutGroups?.Contains(group)??(group==0);
            var paired=group==pairedGroup;
            var series=new XElement(c+"ser",V(c,"idx",0),V(c,"order",0));
            if(paired) series.Add(new XElement(c+"tx",new XElement(c+"v",T("ValueBefore",ar))),new XElement(c+"spPr",new XElement(a+"solidFill",new XElement(a+"srgbClr",new XAttribute("val","A2B59B")))));
            for(var i=0;!paired && i<=range.End-range.Start;i++){
                var color=donut?ChartColor(i,0,0):ChartColor(i,group,0);
                series.Add(new XElement(c+"dPt",V(c,"idx",i),new XElement(c+"spPr",new XElement(a+"solidFill",new XElement(a+"srgbClr",new XAttribute("val",color))))));
            }
            series.Add(new XElement(c+"cat",new XElement(c+"strRef",new XElement(c+"f",$"{escaped}$A${range.Start}:$A${range.End}"))),new XElement(c+"val",new XElement(c+"numRef",new XElement(c+"f",$"{escaped}$B${range.Start}:$B${range.End}"))));
            XElement PrintText()=>new XElement(c+"txPr",
                new XElement(a+"bodyPr"), new XElement(a+"lstStyle"),
                new XElement(a+"p",
                    new XElement(a+"pPr",new XElement(a+"defRPr",
                        new XAttribute("sz",1200),new XAttribute("b",1),
                        new XElement(a+"solidFill",new XElement(a+"srgbClr",new XAttribute("val","000000"))))),
                    new XElement(a+"endParaRPr",new XAttribute("lang","en-US"))));
            var labels=new XElement(c+"dLbls",PrintText(),V(c,"showLegendKey",0),V(c,"showVal",paired?0:1),V(c,"showCatName",0),V(c,"showSerName",0),V(c,"showPercent",donut?1:0));
            var secondSeries=new XElement(c+"ser",V(c,"idx",1),V(c,"order",1),new XElement(c+"tx",new XElement(c+"v",T("ValueAfter",ar))),new XElement(c+"spPr",new XElement(a+"solidFill",new XElement(a+"srgbClr",new XAttribute("val","386B43")))),new XElement(c+"cat",new XElement(c+"strRef",new XElement(c+"f",$"{escaped}$A${range.Start}:$A${range.End}"))),new XElement(c+"val",new XElement(c+"numRef",new XElement(c+"f",$"{escaped}$C${range.Start}:$C${range.End}"))));
            var plot=new XElement(c+"plotArea",new XElement(c+"layout"));
            if(donut){plot.Add(new XElement(c+"doughnutChart",V(c,"varyColors",1),series,labels,V(c,"holeSize",55)));}
            else{
                plot.Add(new XElement(c+"barChart",V(c,"barDir","bar"),V(c,"grouping","clustered"),V(c,"varyColors",paired?0:1),series,paired?secondSeries:null,labels,V(c,"gapWidth",65),V(c,"axId",100),V(c,"axId",200)));
                plot.Add(new XElement(c+"catAx",V(c,"axId",100),new XElement(c+"scaling",V(c,"orientation","maxMin")),V(c,"delete",0),V(c,"axPos","l"),V(c,"tickLblPos","low"),V(c,"crossAx",200),V(c,"crosses","autoZero"),V(c,"auto",1),V(c,"lblAlgn","ctr"),V(c,"lblOffset",100)));
                plot.Add(new XElement(c+"valAx",V(c,"axId",200),new XElement(c+"scaling",V(c,"orientation","minMax")),V(c,"delete",0),V(c,"axPos","b"),new XElement(c+"majorGridlines"),new XElement(c+"numFmt",new XAttribute("formatCode","#,##0"),new XAttribute("sourceLinked",0)),V(c,"tickLblPos","low"),V(c,"crossAx",100),V(c,"crosses","autoZero"),V(c,"crossBetween","between")));
            }
            var title=new XElement(c+"title",new XElement(c+"tx",new XElement(c+"rich",new XElement(a+"bodyPr"),new XElement(a+"lstStyle"),new XElement(a+"p",new XElement(a+"r",new XElement(a+"t",range.Title))))),new XElement(c+"layout"),V(c,"overlay",0));
            var chart=new XElement(c+"chart",title,V(c,"autoTitleDeleted",0),plot);
            if(donut||paired) chart.Add(new XElement(c+"legend",V(c,"legendPos","b"),V(c,"overlay",0)));
            chart.Add(V(c,"plotVisOnly",1));
            Write(chartPath,new XDocument(new XElement(c+"chartSpace",new XAttribute(XNamespace.Xmlns+"a",a),chart,PrintText())));
            types.Root.Add(new XElement(ct+"Override",new XAttribute("PartName","/"+chartPath),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.drawingml.chart+xml")));
            dr.Add(new XElement(pr+"Relationship",new XAttribute("Id",chartId),new XAttribute("Type",rel.NamespaceName+"/chart"),new XAttribute("Target",$"../charts/dashboardChart{n}.xml")));
            XElement Marker(string name,int col,int row)=>new(xdr+name,new XElement(xdr+"col",col),new XElement(xdr+"colOff",0),new XElement(xdr+"row",row),new XElement(xdr+"rowOff",0));
            drawing.Add(new XElement(xdr+"twoCellAnchor",Marker("from",paired?3:2,range.Start-2),Marker("to",paired?10:8,Math.Max(range.Start+14,range.End+1)),new XElement(xdr+"graphicFrame",new XAttribute("macro",""),new XElement(xdr+"nvGraphicFramePr",new XElement(xdr+"cNvPr",new XAttribute("id",maxDrawingId+n),new XAttribute("name",$"Dashboard Chart {n}")),new XElement(xdr+"cNvGraphicFramePr")),new XElement(xdr+"xfrm",new XElement(a+"off",new XAttribute("x",0),new XAttribute("y",0)),new XElement(a+"ext",new XAttribute("cx",0),new XAttribute("cy",0))),new XElement(a+"graphic",new XElement(a+"graphicData",new XAttribute("uri",c.NamespaceName),new XElement(c+"chart",new XAttribute(rel+"id",chartId))))),new XElement(xdr+"clientData")));
        }
        Write(sheetPath,sheet); Write(sheetRels,sr); Write(drawingPath,new XDocument(drawing)); Write(drawingRels,new XDocument(dr)); Write("[Content_Types].xml",types);
    }
    private static void PdfConsolidatedSummary(ColumnDescriptor c,JsonElement totals,JsonElement categories,bool ar){
        decimal V(string key)=>totals.GetProperty(key).GetDecimal();
        var match=categories.GetProperty("match").GetProperty("count").GetDecimal();
        void Panel(IContainer container,float panelWidth,string title,params (string Label,string Value)[] values){
            container.Border(0.5f).BorderColor(InventoryPdfLayout.BorderColor).Column(panel=>{
                panel.Item().Background(InventoryPdfLayout.SectionColor).Padding(6).AlignCenter().Text(title).FontSize(15).Bold();
                foreach(var value in values) panel.Item().BorderTop(0.5f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(4).PaddingHorizontal(6).Row(row=>{
                    var usableWidth = panelWidth - 14f;
                    var label = PdfTableLayout.Compose(value.Label, usableWidth * 1.2f / 2.2f, 13f);
                    var amount = PdfTableLayout.Compose(value.Value, usableWidth / 2.2f, 13f,
                        PdfTableLayout.IsAtomic(value.Value));
                    var height = PdfTableLayout.RowHeight(new[] { label, amount });
                    PdfTableLayout.Draw(row.RelativeItem(1.2f), label, height, center: false);
                    PdfTableLayout.Draw(row.RelativeItem(), amount, height,
                        highlight: InventoryPdfLayout.HighlightFor(value.Label));
                });
            });
        }
        c.Item().PaddingTop(8).ShowEntire().Row(row=>{
            Panel(row.RelativeItem(),(PdfTableLayout.A3ContentWidth - 8f) / 2.35f,T("Summary",ar),(T("TotalItems",ar),N(V("count"))),(T("Match",ar),N(match)),(T("Unmatched",ar),N(V("count")-match)),(T("Percentage",ar),P(V("count")==0?0:100m*match/V("count"))));
            row.ConstantItem(8);
            Panel(row.RelativeItem(1.35f),(PdfTableLayout.A3ContentWidth - 8f) * 1.35f / 2.35f,T("Financial",ar),(T("ValueBefore",ar),N(V("valueBefore"))),(T("ValueAfter",ar),N(V("valueAfter"))),(T("PositiveValue",ar),DirectionalAmount(V("valueIncrease"),1)),(T("NegativeValue",ar),DirectionalAmount(V("valueDecrease"),-1)),(T("Difference",ar),SignedAmount(V("valueDifference"))),(T("DifferencePercent",ar),PercentOrDash(Ratio(V("valueDifference"),V("valueBefore"))*100m)));
        });
        PdfQuantitySummary(c,V("quantityBefore"),V("quantityAfter"),V("quantityIncrease"),V("quantityDecrease"),V("quantityAfter")-V("quantityBefore"),ar,highlight:true);
    }
    private static void PdfLocationChart(ColumnDescriptor c,(string Label,decimal Value)[] before,(string Label,decimal Value)[] after,bool ar){
        if(before.Length==0) return;
        var values=before.Select((x,i)=>(x.Label,Before:x.Value,After:after[i].Value)).ToArray();
        var min=Math.Min(0m,values.Min(x=>Math.Min(x.Before,x.After)));
        var max=Math.Max(0m,values.Max(x=>Math.Max(x.Before,x.After)));
        var span=max-min; if(span==0m) span=1m;
        string F(decimal x)=>x.ToString("0.###",CultureInfo.InvariantCulture);
        var zero=4+492*(-min)/span;
        string Bars(decimal a,decimal b){
            string Bar(decimal v,int y,string color){var end=4+492*(v-min)/span;return $"<rect x='{F(Math.Min(zero,end))}' y='{y}' width='{F(Math.Abs(end-zero))}' height='11' rx='1.5' fill='#{color}'/>";}
            return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 500 28'><rect x='4' y='0' width='492' height='28' fill='#F4F7F1'/>{Bar(a,2,"A2B59B")}{Bar(b,15,"386B43")}<path d='M {F(zero)} 0 V 28' stroke='#64748B' stroke-width='0.75'/></svg>";
        }
        var pageCount=(values.Length+11)/12;
        var perPage=(values.Length+pageCount-1)/pageCount;
        foreach(var chunk in values.Chunk(perPage)){
            c.Item().PageBreak();
            PdfSection(c,ar?"مقارنة قيم المخزون قبل وبعد الجرد (د.ع)":"Inventory value before and after (IQD)",ar);
            c.Item().PaddingVertical(5).Row(row=>{
                row.RelativeItem(2).Text(ar?"الفرع / المستودع":"Branch / warehouse").Bold();
                row.RelativeItem(1.6f).Background("#E0E9DC").Padding(3).AlignCenter().Text(T("ValueBefore",ar)).Bold();
                row.RelativeItem(1.6f).Background("#B7D0B9").Padding(3).AlignCenter().Text(T("ValueAfter",ar)).Bold();
                row.RelativeItem(5).AlignCenter().Text(ar?"مقياس موحد للقيم":"Common value scale").Bold();
            });
            foreach(var item in chunk) c.Item().ShowEntire().BorderBottom(0.5f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(4).Row(row=>{
                const float labelWidth = PdfTableLayout.A3ContentWidth * 2f / 10.2f - 4f;
                const float amountWidth = PdfTableLayout.A3ContentWidth * 1.6f / 10.2f - 4f;
                PdfTableLayout.DrawText(row.RelativeItem(2).AlignMiddle(), item.Label, labelWidth, 14f);
                PdfTableLayout.DrawText(row.RelativeItem(1.6f).AlignMiddle(), N(item.Before), amountWidth, 13f);
                PdfTableLayout.DrawText(row.RelativeItem(1.6f).AlignMiddle(), N(item.After), amountWidth, 13f);
                row.RelativeItem(5).AlignMiddle().Svg(Bars(item.Before,item.After));
            });
        }
    }
    // One nested donut per metric: the inner ring retains the increase/decrease split;
    // the outer ring subdivides each direction by the selected warehouses or branches.
    private sealed record DonutSlice(string Name,decimal Value,bool Increase,double Start,double Fraction,string Color);
    private sealed record DonutLabel(DonutSlice Slice,double X,double Y,bool Right,double LabelY);
    private static void PdfVarianceDonut(IContainer container,JsonElement totals,(string Label,JsonElement Totals)[] locations,bool ar,string title,string upKey,string downKey,string netLabel,string unit,bool compact=false){
        decimal Read(JsonElement t,string key)=>t.GetProperty(key).GetDecimal();
        string F(double x)=>x.ToString("0.####",CultureInfo.InvariantCulture);
        const float width=530f; var height=compact?242f:370f;
        const double cx=265; double cy=height/2d,outer=compact?78:105,inner=compact?55:77,thickness=compact?23:25;
        const string increaseBorder="#E6BD53",decreaseBorder="#809ECD";
        var greens=new[]{"#38764C","#69A778","#245D3D","#8BBA8B","#4B8C57","#A4CBA3","#326A49"};
        var reds=new[]{"#AB3D45","#D47778","#842E37","#DC9994","#BC565A","#E6AEAA","#92333C"};
            var up=Math.Abs(Read(totals,upKey)); var down=Math.Abs(Read(totals,downKey));
            var sum=up+down; var net=up-down;
            var slices=new List<DonutSlice>(); var offset=0d;
            var source=locations.Length==0 && sum>0 ? new[]{(Label:ar?"الإجمالي":"Total",Totals:totals)} : locations;
            void Direction(bool increase,string key,string[] colors){
                var i=0;
                foreach(var location in source){
                    var amount=Math.Abs(Read(location.Totals,key));
                    if(amount==0 || sum==0) continue;
                    var fraction=(double)(amount/sum);
                    slices.Add(new DonutSlice(location.Label,amount,increase,offset,fraction,colors[i++%colors.Length]));
                    offset+=fraction;
                }
            }
            Direction(true,upKey,greens); Direction(false,downKey,reds);
            // Place labels at the ring edge, using native PDF Arabic text rather than SVG glyphs.
            // Balance the two sides only when needed for dense multi-branch selections.
            var anchors=slices.Select(slice=>{
                var angle=2*Math.PI*(slice.Start+slice.Fraction/2)-Math.PI/2;
                return new DonutLabel(slice,cx+Math.Cos(angle)*(outer+13),cy+Math.Sin(angle)*(outer+13),Math.Cos(angle)>=0,0);
            }).ToList();
            var zeros=source.Where(x=>Read(x.Totals,upKey)==0 && Read(x.Totals,downKey)==0).Select(x=>x.Label).ToArray();
            // Zero locations have no sector; show them in the chart's own neutral label area.
            foreach(var name in zeros){
                var right=anchors.Count(x=>x.Right)<=anchors.Count(x=>!x.Right);
                anchors.Add(new DonutLabel(new DonutSlice(name,0,true,0,0,"#87958A"),right?cx+outer:cx-outer,cy+outer+18,right,0));
            }
            var sideCapacity=compact?Math.Max(8,(anchors.Count+1)/2):Math.Max(14,(anchors.Count+1)/2);
            foreach(var side in new[]{false,true}){
                var overflow=anchors.Count(x=>x.Right==side)-sideCapacity;
                if(overflow<=0)continue;
                var move=anchors.Where(x=>x.Right==side).OrderBy(x=>Math.Abs(x.X-cx)).Take(overflow).ToArray();
                foreach(var item in move){var idx=anchors.IndexOf(item);anchors[idx]=item with {Right=!side};}
            }
            var labels=new List<DonutLabel>();
            foreach(var side in new[]{false,true}){
                var group=anchors.Where(x=>x.Right==side).OrderBy(x=>x.Y).ToArray();
                if(group.Length==0)continue;
                var pitch=Math.Min(compact?40d:38d,(height-12d)/group.Length);
                var low=6+pitch/2; var high=height-6-pitch/2;
                var positions=new double[group.Length];
                for(var i=0;i<group.Length;i++)
                    positions[i]=Math.Max(i==0?low:positions[i-1]+pitch,Math.Clamp(group[i].Y,low,high));
                for(var i=group.Length-1;i>=0;i--)
                    positions[i]=Math.Min(positions[i],i==group.Length-1?high:positions[i+1]-pitch);
                for(var i=0;i<group.Length;i++) labels.Add(group[i] with {LabelY=positions[i]});
            }
            var maxSide=Math.Max(anchors.Count(x=>x.Right),anchors.Count(x=>!x.Right));
            var labelHeight=(float)Math.Min(compact?38d:35d,(height-12d)/Math.Max(1,maxSide)-2);
            var svg=new System.Text.StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {F(width)} {F(height)}'>");
            void Ring(double radius,double thickness,double start,double fraction,string color){
                if(fraction<=0)return;
                var full=2*Math.PI*radius;
                if(fraction>=0.999999999d) svg.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radius)}' fill='none' stroke='{color}' stroke-width='{F(thickness)}'/>");
                else svg.Append($"<circle cx='{F(cx)}' cy='{F(cy)}' r='{F(radius)}' fill='none' stroke='{color}' stroke-width='{F(thickness)}' stroke-dasharray='{F(full*fraction)} {F(full)}' transform='rotate({F(start*360-90)} {F(cx)} {F(cy)})'/>");
            }
            Ring(inner,thickness,0,1,"#E4EAE1"); Ring(outer,thickness,0,1,"#E4EAE1");
            if(sum>0){
                Ring(inner,thickness,0,(double)(up/sum),"#38764C");
                Ring(inner,thickness,(double)(up/sum),(double)(down/sum),"#AB3D45");
                foreach(var slice in slices) Ring(outer,thickness,slice.Start,slice.Fraction,slice.Color);
                // Executive report: exactly two separator colors, matching the direction.
                // The detailed report retains its original white separators.
                if(compact){
                    var middle=(inner+outer)/2;
                    foreach(var radius in new[]{inner-thickness/2,middle,outer+thickness/2}){
                        Ring(radius,1.8,0,(double)(up/sum),increaseBorder);
                        Ring(radius,1.8,(double)(up/sum),(double)(down/sum),decreaseBorder);
                    }
                    foreach(var direction in new[]{(Start:0d,Amount:up,Color:increaseBorder),(Start:(double)(up/sum),Amount:down,Color:decreaseBorder)}){
                        if(direction.Amount==0)continue;
                        var a=direction.Start*2*Math.PI-Math.PI/2;
                        svg.Append($"<path d='M {F(cx+(inner-thickness/2)*Math.Cos(a))} {F(cy+(inner-thickness/2)*Math.Sin(a))} L {F(cx+middle*Math.Cos(a))} {F(cy+middle*Math.Sin(a))}' stroke='{direction.Color}' stroke-width='2'/>");
                    }
                }
                foreach(var slice in slices){
                    var a=slice.Start*2*Math.PI-Math.PI/2;
                    var border=compact?(slice.Increase?increaseBorder:decreaseBorder):"white";
                    svg.Append($"<path d='M {F(cx+(outer-thickness/2)*Math.Cos(a))} {F(cy+(outer-thickness/2)*Math.Sin(a))} L {F(cx+(outer+thickness/2)*Math.Cos(a))} {F(cy+(outer+thickness/2)*Math.Sin(a))}' stroke='{border}' stroke-width='{(compact?"2":"0.65")}'/>");
                }
            }
            foreach(var label in labels.Where(x=>x.Slice.Value>0)){
                var target=compact?(label.Right?391d:139d):(label.Right?389d:141d); var elbow=label.Right?385d:145d;
                // Attach the endpoint to the middle of the value row (not the gap between name and value).
                var targetY=compact?label.LabelY+labelHeight*0.225d:label.LabelY;
                var actualRight=label.X>=cx;
                var points=$"{F(label.X)},{F(label.Y)} ";
                if(actualRight!=label.Right){
                    // Route reassigned callouts around the ring, never through its center.
                    var edge=actualRight?cx+outer+14:cx-outer-14;
                    var y=label.Y<cy?cy-outer-18:cy+outer+18;
                    points+=$"{F(edge)},{F(label.Y)} {F(edge)},{F(y)} {F(elbow)},{F(y)} ";
                }
                else points+=$"{F(label.X+(label.Right?1:-1)*3)},{F(label.Y)} ";
                points+=$"{F(elbow)},{F(targetY)} {F(target)},{F(targetY)}";
                var lineColor=compact?(label.Slice.Increase?"#38764C":"#AB3D45"):label.Slice.Color;
                svg.Append($"<polyline points='{points}' fill='none' stroke='{lineColor}' stroke-width='{(compact?"1.35":"1.1")}' stroke-linejoin='round'/><circle cx='{F(label.X)}' cy='{F(label.Y)}' r='1.8' fill='{lineColor}'/>");
                if(compact) svg.Append($"<circle cx='{F(target)}' cy='{F(targetY)}' r='2' fill='{lineColor}'/>");
            }
            svg.Append("</svg>");
            container.Border(0.5f).BorderColor(InventoryPdfLayout.FrameColor).Padding(5).Column(panel=>{
                panel.Item().AlignCenter().Text(title).FontSize(compact?16:18).Bold();
                panel.Item().AlignCenter().Width(width).Height(height).ContentFromLeftToRight().Layers(layers=>{
                    layers.PrimaryLayer().Svg(svg.ToString());
                    layers.Layer().AlignCenter().AlignMiddle().Width(compact?82:112).Column(center=>{
                        center.Item().AlignCenter().Text(netLabel).FontSize(compact?12:13).Bold();
                        center.Item().Height(compact?19:20).ScaleToFit().AlignCenter().Text(SignedAmount(net)).FontSize(compact?15:17).Bold().FontColor(Colors.Black);
                        if(!string.IsNullOrEmpty(unit)) center.Item().AlignCenter().Text(unit).FontSize(12);
                        if(!compact) center.Item().PaddingTop(4).Height(16).ScaleToFit().AlignCenter().Text((ar?"الزيادة ":"Increase ")+DirectionalAmount(up,1)).FontSize(13).FontColor(Colors.Black);
                        if(!compact) center.Item().Height(16).ScaleToFit().AlignCenter().Text((ar?"النقص ":"Decrease ")+DirectionalAmount(down,-1)).FontSize(13).FontColor(Colors.Black);
                    });
                    foreach(var label in labels){
                        var slice=label.Slice; var x=label.Right?391f:0f;
                        var y=(float)(label.LabelY-labelHeight/2);
                        layers.Layer().AlignLeft().AlignTop().PaddingLeft(x).PaddingTop(Math.Max(0,y)).Width(139).Height(labelHeight).Column(block=>{
                            var direction=ar?(slice.Value==0?"":slice.Increase?"زيادة · ":"نقص · "):(slice.Value==0?"":slice.Increase?"Increase · ":"Decrease · ");
                            var name=block.Item().Height(labelHeight*(compact?0.45f:0.52f)).ScaleToFit();
                            if(ar) name=name.ContentFromRightToLeft();
                            var nameText=compact && slice.Value>0?slice.Name+" — "+(ar?(slice.Increase?"زيادة":"نقص"):(slice.Increase?"Increase":"Decrease")):slice.Name;
                            (compact?(label.Right?name.AlignLeft():name.AlignRight()):name.AlignCenter()).Text(nameText).FontSize(14).Bold();
                            var value=block.Item().Height(labelHeight*(compact?0.55f:0.48f)).ScaleToFit();
                            if(ar) value=value.ContentFromRightToLeft();
                            var text=(compact?"":direction)+DirectionalAmount(slice.Value,slice.Increase?1:-1)+(sum>0 && slice.Value>0?" ("+P(100m*slice.Value/sum)+")":"");
                            if(compact){
                                // Chart-facing alignment makes the leader and the highlighted amount touch.
                                value=label.Right?value.AlignLeft():value.AlignRight();
                                value.AlignMiddle().Text(t=>{
                                    var span=t.Span(text).FontSize(15).Bold().FontColor(Colors.Black);
                                    if(slice.Value>0)span.BackgroundColor(slice.Increase?InventoryPdfLayout.HighlightGreen:"#F8D9D9");
                                });
                            }else value.AlignCenter().Text(text).FontSize(13).Bold().FontColor(Colors.Black);
                        });
                    }
                });
            });
    }
    private static void PdfDifferenceCharts(ColumnDescriptor c,JsonElement totals,(string Label,JsonElement Totals)[] locations,bool singleBranch,bool ar){
        c.Item().PageBreak();
        // Keep the heading and both charts together; a heading-only page is not useful.
        PdfBlock(c,ar?"تحليل فروقات الجرد":"Inventory difference analysis",ar,block=>{
            block.Item().PaddingTop(3).Row(row=>{
                PdfVarianceDonut(row.RelativeItem(),totals,locations,ar,T("Quantity",ar),"quantityIncrease","quantityDecrease",T("QuantityDifference",ar),"");
                row.ConstantItem(10);
                PdfVarianceDonut(row.RelativeItem(),totals,locations,ar,T("Financial",ar),"valueIncrease","valueDecrease",T("ValueDifference",ar),ar?"د.ع":"IQD");
            });
        });
    }
    private static void PdfBars(ColumnDescriptor c,string title,(string Label,decimal Value)[] data,bool ar){
        if(data.Length==0) return;
        var group=data.Length==5 ? 0 : 1;
        var min=Math.Min(0m,data.Select(x=>x.Value).DefaultIfEmpty(0m).Min());
        var max=Math.Max(0m,data.Select(x=>x.Value).DefaultIfEmpty(0m).Max());
        var span=max-min; if(span==0) span=1;
        string F(decimal x)=>x.ToString("0.###",CultureInfo.InvariantCulture);
        var zero=10+480*(-min)/span;
        var total=data.Sum(x=>x.Value);
        for(var i=0;i<data.Length;i++){
            var item=data[i]; var color=ChartColor(i,group,item.Value);
            var end=10+480*(item.Value-min)/span;
            var svg=$"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 500 26'><rect x='10' y='0' width='480' height='26' fill='#F4F7F1'/><path d='M {F(zero)} 0 V 26' stroke='#64748B' stroke-width='1'/><rect x='{F(Math.Min(zero,end))}' y='4' width='{F(Math.Abs(end-zero))}' height='18' rx='2' fill='#{color}'/></svg>";
            void Bar(ColumnDescriptor column) {
                column.Item().PaddingVertical(3).Row(r=>{
                    r.RelativeItem(3).Text(item.Label);
                    r.RelativeItem(2).AlignCenter().Text(N(item.Value)+(group==0 && total>0 ? " ("+P(100m*item.Value/total)+")" : ""));
                    r.RelativeItem(5).AlignMiddle().Svg(svg);
                });
            }
            if(i==0) PdfBlock(c,title,ar,Bar);
            else Bar(c);
        }
    }
    private static decimal? Ratio(decimal delta,decimal before) => before == 0m ? (decimal?)null : delta / before;
    private static string PercentOrDash(decimal? value) => value.HasValue ? P(value.Value) : "—";
    private async Task<List<PotentialMatchPair>> LoadPairs(int id,CancellationToken ct){
        var result = new List<PotentialMatchPair>();
        for(var page = 1;;page++){
            var response = await _sender.Send(new GetPotentialMatchesQuery(id,page,100),ct);
            result.AddRange(response.Items);
            if(result.Count >= response.TotalCount || response.Items.Count == 0) break;
        }
        return result;
    }
    private sealed record Detail(string Code,string Name,string? Name2,decimal? Before,decimal? After,decimal? BeforeValue,decimal? AfterValue,decimal? BeforePrice,decimal? AfterPrice,bool NoUnit){
        public decimal QtyDelta => (After ?? 0m)-(Before ?? 0m);
        public decimal ValueDelta => (AfterValue ?? 0m)-(BeforeValue ?? 0m);
        public bool PriceChanged => BeforePrice.HasValue && AfterPrice.HasValue && Math.Abs(AfterPrice.Value-BeforePrice.Value)>=500m;
    }
    private async Task<List<Detail>> LoadDetails(int id,CancellationToken ct){
        return await _context.InventoryDetails.AsNoTracking().Where(x => x.InventorySessionId == id && !x.Item!.IsDeleted).Select(x => new Detail(x.Item!.ItemCode,x.Item.ItemName1,x.Item.ItemName2,x.QuantityBefore,x.QuantityAfter,x.BeforeValue,x.AfterValue,x.ConsumerPriceBefore,x.ConsumerPriceAfter,!x.Item.UnitId.HasValue)).ToListAsync(ct);
    }
    private static IEnumerable<(string Key,IEnumerable<Detail> Rows)> DetailSections(List<Detail> rows){
        yield return ("TopPositive",rows.Where(x => x.ValueDelta>0).OrderByDescending(x => x.ValueDelta).Take(10));
        yield return ("TopNegative",rows.Where(x => x.ValueDelta<0).OrderBy(x => x.ValueDelta).Take(10));
        yield return ("TopQuantity",rows.Where(x => x.QtyDelta!=0).OrderByDescending(x => Math.Abs(x.QtyDelta)).Take(10));
        yield return ("Doubled",rows.Where(x => InventoryIndicators.IsDoubled(x.Before,x.After)).OrderByDescending(x=>x.QtyDelta).ThenBy(x=>x.Code));
    }
    private static string[] DetailHeaders(bool ar) => new[]{T("ItemCode",ar),T("ItemName",ar),T("ItemName2",ar),T("BeforeQty",ar),T("AfterQty",ar),T("QuantityDifference",ar),T("ValueBefore",ar),T("ValueAfter",ar),T("ValueDifference",ar),T("BeforePrice",ar),T("AfterPrice",ar),T("Status",ar)};
    private static object?[] DetailCells(Detail x,bool ar) => new object?[]{x.Code,x.Name,x.Name2,x.Before,x.After,x.QtyDelta,x.BeforeValue,x.AfterValue,x.ValueDelta,x.BeforePrice,x.AfterPrice,string.Join(" / ",new[]{!x.Before.HasValue && x.After.HasValue ? T("NewlyCounted",ar):null,x.Before.HasValue && (!x.After.HasValue || (x.Before != 0m && x.After == 0m)) ? T("FullyDepleted",ar):null,x.PriceChanged ? T("PriceChanged",ar):null,x.NoUnit ? T("UnitNotDefined",ar):null,InventoryIndicators.IsDoubled(x.Before,x.After) ? T("Doubled",ar):null}.Where(v => v!=null))};
    private static string[] PairHeaders(bool ar) => new[]{T("Surplus",ar)+" - "+T("ItemCode",ar),T("Surplus",ar)+" - "+T("ItemName",ar),T("ItemName2",ar),T("QuantityIncrease",ar),T("Deficit",ar)+" - "+T("ItemCode",ar),T("Deficit",ar)+" - "+T("ItemName",ar),T("ItemName2",ar),T("QuantityDecrease",ar),T("Gap",ar),T("Percentage",ar),T("Unit",ar)};
    private static object?[] PairCells(PotentialMatchPair x,bool ar) => new object?[]{x.SurplusItemCode,x.SurplusItemName,x.SurplusItemName2,x.SurplusQuantity,x.DeficitItemCode,x.DeficitItemName,x.DeficitItemName2,x.DeficitQuantity,x.QuantityGap,P(x.DifferencePercent),ar ? x.UnitNameArabic : x.UnitNameEnglish ?? x.UnitNameArabic};
    private static void ExcelData(XLWorkbook book,string title,bool ar,string[] headers,IEnumerable<object?[]> rows,string? note=null){
        var ws=book.Worksheets.Add(title.Length>31 ? title.Substring(0,31):title);
        ws.RightToLeft=ar; ws.ShowGridLines=false; ws.Style.Font.FontName="Arial"; ws.Style.Font.FontSize=14; ws.Style.Font.Bold=true;
        ws.Range(1,1,1,headers.Length).Merge(); ws.Cell(1,1).Value=title; ws.Row(1).Height=30;
        var row=2;
        if(note!=null){ws.Range(row,1,row,headers.Length).Merge(); ws.Cell(row++,1).Value=note;}
        for(var i=0;i<headers.Length;i++){ws.Cell(row,i+1).Value=headers[i]; ws.Column(i+1).Width=24;}
        ws.Range(row,1,row,headers.Length).Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Navy);
        ws.Range(row,1,row,headers.Length).Style.Font.FontColor=XLColor.White;
        ws.Range(row,1,row,headers.Length).Style.Alignment.WrapText=true; ws.Row(row).Height=42;
        var headerRow=row++;
        foreach(var values in rows){
            for(var i=0;i<values.Length;i++){var cell=ws.Cell(row,i+1);cell.Value=XLCellValue.FromObject(values[i] ?? "—");cell.Style.Alignment.WrapText=true;if(values[i] is decimal) cell.Style.NumberFormat.Format="#,##0.00;(#,##0.00)";}
            if(row%2==0) ws.Range(row,1,row,headers.Length).Style.Fill.BackgroundColor=XLColor.FromHtml("#"+Light);
            ws.Row(row++).Height=42;
        }
        if(row==headerRow+1) ws.Cell(row++,1).Value=T("NoData",ar);
        ws.Range(headerRow,1,row-1,headers.Length).SetAutoFilter();
    }
    private static void PdfConsolidatedIndicators(ColumnDescriptor c,JsonElement categoriesJson,bool ar){
        // Four bounded rows. Keep this compact section together rather than leaving
        // one indicator alone on a continuation page. Details for doubled stay hidden.
        c.Item().ShowEntire().Column(block=>PdfData(block,ar?"مؤشرات إضافية":"Additional indicators",IndicatorHeaders(ar),
            new[]{"priceChanged","unitNotDefined","offsetting","doubled"}.Select(key=>ConsolidatedIndicatorRow(key,IndicatorCells(key,ar,categoriesJson.GetProperty(key)))),
            ar,CountOnlyNote(ar),compact:true,newPage:false,grouped:"indicatorCounts"));
    }
    private static void PdfData(ColumnDescriptor c,string title,string[] headers,IEnumerable<object?[]> rows,bool ar,string? note=null,bool compact=false,bool newPage=true,string? grouped=null,float[]? customWidths=null){
        var largeSummary = grouped is "status" or "statusDetailed" or "indicator" or "indicatorCounts";
        var compactIndicators=compact && grouped=="indicatorCounts";
        var fontSize = compactIndicators ? 13.5f : largeSummary ? 16f : headers.Length >= 16 ? 12f : compact ? 13f : headers.Length >= 13 ? 13.5f : 15f;
        var bodyPadding = compactIndicators ? 3f : largeSummary ? 5f : 4f;
        var sourceRows = rows.ToArray();
        var formattedRows = sourceRows.Select(values => values.Select((value, i) =>
            value is decimal number ? ReportAmount(headers[i],number,ar) : value?.ToString() ?? "—").ToArray()).ToArray();
        if(newPage) c.Item().PageBreak();
        c.Item().PaddingTop(12).Table(t => {
            var weights = customWidths ?? (grouped=="statusDetailed" ? new float[]{150,65,80,80,75,106,106,125,125,125}
                : grouped=="status" ? new float[]{150,60,85,85,112,112,125,125,58}
                : grouped=="indicatorCounts" ? new float[]{142,82,60,60,70,70,96,96,126,126,112,112,120}
                : grouped=="location" || grouped=="indicator" ? new float[]{135,53,75,75,63,63,102,102,124,124,105,105,110}
                : grouped=="sessions" ? new float[]{100,125,78,55,73,73,63,63,112,112,100,100,105}
                : compact && headers.Length == 17 ? new float[]{75,83,62,112,91,84,37,44,44,44,44,60,60,70,70,70,90}
                : headers.Length == 12 ? new float[]{66,135,105,60,60,62,85,85,85,70,70,110}
                : headers.Length == 13 && headers[0] == T("Branch",ar) ? new float[]{108,110,78,58,65,65,65,65,95,95,95,95,95}
                : headers.Length == 13 ? new float[]{140,55,66,66,66,66,92,92,103,103,98,98,103}
                : headers.Length == 11 ? new float[]{65,145,100,65,65,145,100,65,70,55,65}
                : headers.Length == 9 ? new float[]{150,60,85,85,105,105,115,115,65}
                : Enumerable.Repeat(1f,headers.Length).ToArray());
            var widths = PdfTableLayout.Allocate(PdfTableLayout.A3ContentWidth, weights, headers, formattedRows, fontSize);
            // Use one readable size per numeric group, measured against the longest value.
// Keep the current table width and row heights unchanged.
float UniformNumberSize(bool financial)
{
    var sizes = formattedRows.SelectMany((row, rowIndex) => row.Select((value, column) =>
        sourceRows[rowIndex][column] is decimal &&
        ((grouped == "location" && (column >= 7) == financial) ||
         (grouped == "sessions" && (column >= 9) == financial))
            ? PdfTableLayout.Compose(value, widths[column] - 4f, 13.5f, atomic: true).FontSize
            : 13.5f));
    return sizes.DefaultIfEmpty(13.5f).Min();
}
var financialNumberSize = grouped is "location" or "sessions" ? UniformNumberSize(true) : 13.5f;
var quantityNumberSize = grouped is "location" or "sessions" ? UniformNumberSize(false) : 13.5f;
t.ColumnsDefinition(cols => { foreach(var width in widths) cols.RelativeColumn(width); });
            t.Header(h => {
                h.Cell().ColumnSpan((uint)headers.Length).Background(InventoryPdfLayout.SectionColor)
                    .BorderBottom(0.5f).BorderColor(InventoryPdfLayout.FrameColor).PaddingVertical(7).PaddingHorizontal(8)
                    .Text(title).Bold().FontSize(compact?14:16).FontColor(Colors.Black);
                if(note!=null) h.Cell().ColumnSpan((uint)headers.Length).PaddingVertical(5).PaddingHorizontal(4).Text(note).FontColor(Colors.Black);
                void H(IContainer cell, string label, int first, int span = 1)
                {
                    var header = compactIndicators || grouped is "status" or "statusDetailed"
                        ? cell.Background(InventoryPdfLayout.SectionColor).Border(.75f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(4).PaddingHorizontal(2.5f).AlignCenter().AlignMiddle()
                        : InventoryPdfLayout.TableHeader(cell);
                    PdfTableLayout.DrawHeader(header, label, widths.Skip(first).Take(span).Sum(),
                        grouped is "status" or "statusDetailed" ? 14f : fontSize);
                }
                var qty = ar?"الكميات":"Quantities";
                var prices = ar?"مجموع أسعار المستهلك (د.ع)":"Consumer price sums (IQD)";
                var money = ar?"القيم المالية (د.ع)":"Financial values (IQD)";
                var prior=ar?"قبل الجرد":"Before"; var later=ar?"بعد الجرد":"After";
                var increase=ar?"الزيادة":"Increase"; var decrease=ar?"النقص":"Decrease"; var diff=ar?"صافي الفرق":"Net difference";
                if (grouped == "status")
                {
                    H(h.Cell().RowSpan(2), headers[0], 0);
                    H(h.Cell().RowSpan(2), headers[1], 1);
                    H(h.Cell().ColumnSpan(2), qty, 2, 2);
                    H(h.Cell().ColumnSpan(2), prices, 4, 2);
                    H(h.Cell().ColumnSpan(2), money, 6, 2);
                    H(h.Cell().RowSpan(2), headers[8], 8);
                    var labels = new[] { prior, later, prior, later, prior, later };
                    for (var i = 0; i < labels.Length; i++) H(h.Cell(), labels[i], i + 2);
                }
                else if (grouped == "statusDetailed")
                {
                    H(h.Cell().RowSpan(2), headers[0], 0);
                    H(h.Cell().RowSpan(2), headers[1], 1);
                    H(h.Cell().ColumnSpan(2), qty, 2, 2);
                    H(h.Cell().RowSpan(2), headers[4], 4);
                    H(h.Cell().ColumnSpan(2), prices, 5, 2);
                    H(h.Cell().ColumnSpan(3), money, 7, 3);
                    var labels = new[] { prior, later, prior, later, prior, later, headers[9] };
                    var columns = new[] { 2, 3, 5, 6, 7, 8, 9 };
                    for (var i = 0; i < labels.Length; i++) H(h.Cell(), labels[i], columns[i]);
                }
                else if (grouped == "indicatorCounts")
                {
                    H(h.Cell().RowSpan(2), headers[0], 0);
                    H(h.Cell().ColumnSpan(3), ar ? "عدد الأصناف" : "Item counts", 1, 3);
                    H(h.Cell().ColumnSpan(2), qty, 4, 2);
                    H(h.Cell().ColumnSpan(2), prices, 6, 2);
                    H(h.Cell().ColumnSpan(5), money, 8, 5);
                    var labels = new[] { ar ? "الإجمالي" : "Total", increase, decrease, prior, later, prior, later, prior, later, increase, decrease, diff };
                    for (var i = 0; i < labels.Length; i++) H(h.Cell(), labels[i], i + 1);
                }
                else if (grouped is "location" or "indicator" or "sessions")
                {
                    var sessions = grouped == "sessions";
                    var first = sessions ? 4 : 2;
                    for (var i = 0; i < first; i++)
                        H(h.Cell().RowSpan(2), i == 0 && !sessions
                            ? grouped == "indicator" ? (ar ? "المؤشر" : "Indicator") : (ar ? "الفرع / المستودع" : "Location")
                            : headers[i], i);
                    H(h.Cell().ColumnSpan(4), qty, first, 4);
                    if (!sessions) H(h.Cell().ColumnSpan(2), prices, first + 4, 2);
                    H(h.Cell().ColumnSpan(5), money, first + (sessions ? 4 : 6), 5);
                    var labels = new List<string> { prior, later, increase, decrease };
                    if (!sessions) labels.AddRange(new[] { prior, later });
                    labels.AddRange(new[] { prior, later, increase, decrease, diff });
                    for (var i = 0; i < labels.Count; i++) H(h.Cell(), labels[i], first + i);
                }
                else
                {
                    for (var i = 0; i < headers.Length; i++) H(h.Cell(), headers[i], i);
                }
            });
            for (var rowIndex = 0; rowIndex < formattedRows.Length; rowIndex++)
            {
                var values = formattedRows[rowIndex];
                var total = string.Equals(values[0], ar ? "الإجمالي" : "Total", StringComparison.Ordinal);
                var blocks = PdfTableLayout.ComposeRow(values, widths, fontSize, headers: headers);
                var height = PdfTableLayout.RowHeight(blocks, compactIndicators ? 20f : largeSummary ? 24f : 20f);

                for (var i = 0; i < blocks.Length; i++)
                {
                    var cell = InventoryPdfLayout.TableBody(t.Cell(), rowIndex % 2 == 1, total, bodyPadding);
                    var highlight = sourceRows[rowIndex][i] is decimal
                        ? InventoryPdfLayout.HighlightFor(headers[i])
                        : null;
                    if (grouped == "statusDetailed" &&
                        headers[i] == T("ValueDifference", ar) &&
                        sourceRows[rowIndex][i] is decimal)
                    {
                        highlight = InventoryStatusHighlight(values[0], ar) ?? highlight;
                    }

                    var isNumber = (grouped is "location" or "sessions") && sourceRows[rowIndex][i] is decimal;
var financial = grouped == "location" ? i >= 7 : i >= 9;
var numericBlock = isNumber
    ? PdfTableLayout.Compose(values[i], widths[i] - 4f,
        financial ? financialNumberSize : quantityNumberSize, atomic: true)
    : blocks[i];
PdfTableLayout.Draw(cell, numericBlock, height, highlight: highlight);
                }
            }

            if (formattedRows.Length == 0)
                t.Cell().ColumnSpan((uint)headers.Length).Padding(5).Text(T("NoData", ar));

        });
    }
    private static readonly string[] StatusNumberKeys = {"count","quantityBefore","quantityAfter","priceSumBefore","priceSumAfter","valueBefore","valueAfter"};
    private static decimal[] StatusNumbers(JsonElement totals) => StatusNumberKeys.Select(key=>totals.GetProperty(key).GetDecimal()).ToArray();

    private static string[] StatusHeaders(bool ar) => new[]{T("Status",ar),ar?"عدد الأصناف":"Item count",T("BeforeQty",ar),T("AfterQty",ar),ar?"مجموع أسعار المستهلك قبل":"Consumer prices before (sum)",ar?"مجموع أسعار المستهلك بعد":"Consumer prices after (sum)",T("ValueBefore",ar),T("ValueAfter",ar),T("Percentage",ar)};
    private static string CountOnlyNote(bool ar) => ar?"تعرض أعداد الأصناف المتطابقة والمضاعفة فقط؛ الإجماليات العامة تشمل جميع الأصناف.":"Matched and doubled items are shown by count only; overall totals include all items.";
    private static object?[] ConsolidatedIndicatorRow(string key,object?[] cells){
        if(key=="doubled") for(var i=2;i<cells.Length;i++) cells[i]=null;
        return cells;
    }
    private static List<object?[]> StatusRows(JsonElement categories,decimal[] totals,bool ar,bool excel=false,bool matchedCountOnly=false){
        // Use the five mutually exclusive quantity statuses. Price-change, undefined unit
        // and offsetting items are independent flags, not additional status counts.
        var statuses = new[]{("increase","Increase"),("decrease","Decrease"),("match","Match"),("newlyCounted","NewlyCounted"),("fullyDepleted","FullyDepleted")};
        var rows = new List<object?[]>();
        var assigned = new decimal[StatusNumberKeys.Length];
        object?[] Cells(string label,decimal[] numbers){
            var ratio=totals[0]==0m?0m:numbers[0]/totals[0];
            return new object?[]{label}.Concat(numbers.Select(x=>(object?)x)).Append(excel?(object)ratio:P(Math.Round(ratio*100m,2))).ToArray();
        }
        foreach(var (key,status) in statuses){
            var numbers = StatusNumbers(categories.GetProperty(key));
            for(var i=0;i<assigned.Length;i++) assigned[i]+=numbers[i];
            var cells=Cells(StatusLabel(status,ar),numbers);
            if(matchedCountOnly && key=="match") for(var i=2;i<=7;i++) cells[i]=null;
            rows.Add(cells);
        }
        // Keep the report reconcilable even if a historical row has neither quantity.
        var remaining = totals.Select((number,index)=>number-assigned[index]).ToArray();
        if(remaining.Any(x=>x!=0m)) rows.Add(Cells(ar?"أصناف غير مصنفة":"Unclassified items",remaining));
        rows.Add(Cells(ar?"الإجمالي":"Total",totals));
        return rows;
    }
    private static void PdfStatusTable(ColumnDescriptor c,JsonElement categories,decimal[] totals,bool ar,bool newPage=false,bool detailed=false,bool matchedCountOnly=false){
        if(newPage) c.Item().PageBreak();
        if (!detailed)
        {
            // The complete individual table can exceed one page. Keep only each row
            // together and repeat the header, rather than constraining the entire table.
            PdfData(c,T("Statuses",ar),StatusHeaders(ar),StatusRows(categories,totals,ar),ar,newPage:false,grouped:"status");
            return;
        }
        var original=StatusHeaders(ar);
        var headers=new[]{original[0],original[1],original[2],original[3],ar?"نسبة عدد الأصناف (%)":"Item count (%)",original[4],original[5],original[6],original[7],T("ValueDifference",ar)};
        var rows=StatusRows(categories,totals,ar,matchedCountOnly:matchedCountOnly).Select(r=>new object?[]{r[0],r[1],r[2],r[3],r[8],r[4],r[5],r[6],r[7],r[7] is decimal after && r[6] is decimal before ? (object)(after-before) : null});
        // The complete consolidated report is multipage. Cairo line metrics and the
        // optional unclassified row can make this table taller than a fresh page.
        // Let QuestPDF paginate the table itself; PdfData repeats its title and headers.
        PdfData(c,T("Statuses",ar),headers,rows,ar,matchedCountOnly?CountOnlyNote(ar):null,newPage:false,grouped:"statusDetailed");
    }

    private static void PdfQuantitySummary(ColumnDescriptor c,InventoryQuantitySummary quantity,bool ar)
        => PdfQuantitySummary(c,quantity.TotalQuantityBefore,quantity.TotalQuantityAfter,quantity.QuantityIncrease,quantity.QuantityDecrease,quantity.QuantityDifference,ar);
    private static void PdfQuantitySummary(ColumnDescriptor c,decimal before,decimal after,decimal increase,decimal decrease,decimal net,bool ar,bool highlight=true){
        static IContainer Cell(IContainer container) => container.Border(0.5f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(5).PaddingHorizontal(8).AlignMiddle();
        void Metric(IContainer container,string label,decimal value){
            Cell(container).Column(col=>{
                const float width = PdfTableLayout.A3ContentWidth / 3f - 18f;
                PdfTableLayout.DrawText(col.Item(), label, width, 14f);
                PdfTableLayout.DrawText(col.Item().PaddingTop(3), ReportAmount(label,value,ar), width, 17f,
                    highlight && label == T("QuantityDifference",ar) ? InventoryPdfLayout.HighlightYellow : null);
            });
        }
        PdfBlock(c,T("Quantity",ar),ar,block=>block.Item().Table(table=>{
            table.ColumnsDefinition(cols=>{cols.RelativeColumn();cols.RelativeColumn();cols.RelativeColumn();});
            Metric(table.Cell().Row(1).Column(1).RowSpan(2),T("QuantityBefore",ar),before);
            Metric(table.Cell().Row(1).Column(2).RowSpan(2),T("QuantityAfter",ar),after);
            Metric(table.Cell().Row(1).Column(3),ar?"مجموع الزيادة بالكمية":"Total quantity increase",Math.Abs(increase));
            Metric(table.Cell().Row(2).Column(3),ar?"مجموع النقص بالكمية":"Total quantity decrease",Math.Abs(decrease));
            Metric(table.Cell().Row(3).Column(1).ColumnSpan(3).Background(InventoryPdfLayout.TotalRowColor),T("QuantityDifference",ar),net);
        }));
    }

    private static IContainer PdfSectionCell(IContainer container) => container.PaddingTop(8).PaddingBottom(4)
        .BorderBottom(0.5f).BorderColor(InventoryPdfLayout.BorderColor).Background(InventoryPdfLayout.SectionColor).PaddingVertical(5).PaddingHorizontal(8);
    private static void PdfSection(ColumnDescriptor c,string title,bool ar,bool compact=false)
    {
        PdfSectionCell(c.Item()).Text(title).Bold().FontSize(compact?13:16).FontColor(Colors.Black);
    }
    // A small summary and its heading must fit together, or move to the next page together.
    private static void PdfBlock(ColumnDescriptor c,string title,bool ar,Action<ColumnDescriptor> content)
    {
        c.Item().ShowEntire().Column(block => {
            PdfSection(block,title,ar);
            content(block);
        });
    }
    private static void PdfTitledPairs(ColumnDescriptor c,string title,bool ar,params (string Label,string Value)[] pairs)
        => PdfBlock(c,title,ar,block=>PdfPairs(block,ar,pairs));
    private static void PdfPairs(ColumnDescriptor c,bool ar,params (string Label,string Value)[] pairs)
    {
        c.Item().Table(t =>
        {
            t.ColumnsDefinition(cols => { cols.RelativeColumn(); cols.RelativeColumn(); });
            for(var i = 0;i < pairs.Length;i += 2)
            {
                var first = pairs[i];
                (string Label,string Value) second = i + 1 < pairs.Length ? pairs[i + 1] : (Label:"",Value:"");
                foreach(var pair in new[]{first,second}){
                    t.Cell().Border(0.5f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(5).PaddingHorizontal(8).Column(col=>{
                        const float width = PdfTableLayout.A3ContentWidth / 2f - 18f;
                        PdfTableLayout.DrawText(col.Item(), pair.Label, width, 13f);
                        PdfTableLayout.DrawText(col.Item().PaddingTop(3), pair.Value, width, 15f,
                            InventoryPdfLayout.HighlightFor(pair.Label));
                    });
                }
            }
        });
    }
    private static void PdfThreeColumn(ColumnDescriptor c,string title,bool ar,string a,string b,string d,List<(string,string,string)> rows)
    {
        var headers = new[] { a, b, d };
        var values = rows.Select(row => new[] { row.Item1, row.Item2, row.Item3 }).ToArray();
        if (values.Length == 0)
            values = new[] { new[] { "—", "—", "—" } };

        var widths = PdfTableLayout.Allocate(PdfTableLayout.A3ContentWidth, new float[] { 2, 4, 2 }, headers, values, 14f);
        c.Item().Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                foreach (var width in widths) cols.RelativeColumn(width);
            });
            table.Header(header =>
            {
                PdfSectionCell(header.Cell().ColumnSpan(3)).Text(title).Bold().FontSize(16).FontColor(Colors.Black);
                for (var i = 0; i < headers.Length; i++)
                    PdfTableLayout.DrawHeader(InventoryPdfLayout.TableHeader(header.Cell()), headers[i], widths[i], 14f);
            });
            for (var rowIndex = 0; rowIndex < values.Length; rowIndex++)
            {
                var blocks = PdfTableLayout.ComposeRow(values[rowIndex], widths, 14f);
                var height = PdfTableLayout.RowHeight(blocks);
                foreach (var block in blocks)
                    PdfTableLayout.Draw(InventoryPdfLayout.TableBody(table.Cell(), rowIndex % 2 == 1), block, height);
            }
        });
    }
    private static void PdfHeader(TableDescriptor table,string text) => table.Cell().Background("#" + Pale)
        .Padding(6).AlignCenter().Text(text).Bold().FontColor(Colors.Black).FontSize(14);

}
