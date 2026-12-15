
using ClosedXML.Excel;
using InventorySystem.Application.Features.InventorySessions.Queries;
using InventorySystem.Application.Common.Interfaces;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparisonExport;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryComparison;
using MediatR;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed class ComparisonExportService : IComparisonExportService
{
    private readonly ISender _sender;
    private readonly IApplicationDbContext _context;

    public ComparisonExportService(ISender sender, IApplicationDbContext context){
        _sender = sender;
        _context = context;
    }

    private static byte[] Logo(bool pdf = false){
        using var source = typeof(ComparisonExportService).Assembly.GetManifestResourceStream(pdf ? "ReportPdfLogo.png" : "ComparisonLogo.png")!;
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static string FilterInfo(int sessionId, string? itemCode, string? itemName, int? categoryId, int? unitId, string? status, bool withoutUnit, string language, int count){
        return $"{T("Count",language)}: {count} | {T("Search",language)}: {itemCode ?? itemName ?? T("All",language)} | {T("Status",language)}: {T(status ?? "All",language)} | {T("Unit",language)}: {(withoutUnit ? T("WithoutUnit",language) : unitId?.ToString() ?? T("All",language))} | {T("Category",language)}: {categoryId?.ToString() ?? T("All",language)}";
    }

    private async Task<(string Branch, string Store, DateTime Date, string Type, string Number)> Metadata(int id, string language, CancellationToken ct){
        var session = await _context.InventorySessions.AsNoTracking().Include(x => x.Branch).Include(x => x.Store).FirstAsync(x => x.Id == id && !x.IsDeleted,ct);
        return (Ar(language) ? session.Branch?.BranchNameArabic ?? "" : session.Branch?.BranchNameEnglish ?? session.Branch?.BranchNameArabic ?? "", Ar(language) ? session.Store?.StoreNameArabic ?? "" : session.Store?.StoreNameEnglish ?? session.Store?.StoreNameArabic ?? "", session.InventoryDate, T(session.InventoryType.ToString(),language), Convert.ToString(session.SessionNumber) ?? "");
    }
    private async Task<string?> SessionDataState(int id,CancellationToken ct){
        if(!await _context.InventorySessions.AsNoTracking().AnyAsync(x=>x.Id==id && !x.IsDeleted && x.Status=="Completed",ct))return null;
        var presence=await _context.InventoryDetails.AsNoTracking().Where(x=>x.InventorySessionId==id && !x.Item!.IsDeleted).GroupBy(x=>1)
            .Select(g=>new {BeforeCount=g.Count(x=>x.QuantityBefore.HasValue),AfterCount=g.Count(x=>x.QuantityAfter.HasValue)}).FirstOrDefaultAsync(ct);
        return InventoryDataState.Classify((presence?.BeforeCount??0)>0,(presence?.AfterCount??0)>0);
    }
    private static string ReportTitle(string? status, string language, string? search, int? unitId, bool withoutUnit, int? categoryId){
        var parts = new List<string>{T("Title",language)};
        if(!string.IsNullOrWhiteSpace(status) && status != "All") parts.Add(T(status,language));
        if(!string.IsNullOrWhiteSpace(search)) parts.Add(T("Search",language)+": "+search);
        if(withoutUnit) parts.Add(T("WithoutUnit",language));
        else if(unitId.HasValue) parts.Add(T("Unit",language)+" "+unitId);
        if(categoryId.HasValue) parts.Add(T("Category",language)+" "+categoryId);
        return string.Join(" - ",parts);
    }
    public async Task<string> GetFileNameAsync(int id,string extension,string language,string? status,string? search,int? unitId,bool withoutUnit,int? categoryId,CancellationToken ct){
        var m = await Metadata(id,language,ct);
        var parts = new List<string>{T("Title",language),m.Branch,m.Store,m.Type};
        if(!string.IsNullOrWhiteSpace(status) && status != "All") parts.Add(T(status,language));
        if(!string.IsNullOrWhiteSpace(search)) parts.Add(T("Search",language)+" "+search);
        if(withoutUnit) parts.Add(T("WithoutUnit",language));
        else if(unitId.HasValue){
            var unit = await _context.Units.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==unitId.Value,ct);
            parts.Add(T("Unit",language)+" "+(unit == null ? unitId.Value.ToString() : Ar(language) ? unit.UnitNameArabic : unit.UnitNameEnglish ?? unit.UnitNameArabic));
        }
        if(categoryId.HasValue){
            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==categoryId.Value,ct);
            parts.Add(T("Category",language)+" "+(category == null ? categoryId.Value.ToString() : Ar(language) ? category.CategoryNameArabic : category.CategoryNameEnglish ?? category.CategoryNameArabic));
        }
        parts.Add(m.Date.ToString("dd-MM-yyyy",System.Globalization.CultureInfo.InvariantCulture));
        var name = string.Join(" - ",parts);
        foreach(var c in Path.GetInvalidFileNameChars().Concat(new[]{'/', '\\', ':', '*', '?', '"', '<', '>', '|'})) name = name.Replace(c,'-');
        return name + "." + extension;
    }
    private static bool Ar(string language) =>
        language.Equals("ar",StringComparison.OrdinalIgnoreCase);

    private static string T(string key,string language)
    {
        var ar = new Dictionary<string,string>
        {
            ["Branch"]="الفرع",
            ["Store"]="المستودع",
            ["Date"]="تاريخ الجرد",
            ["Generated"]="تاريخ إصدار التقرير",
            ["Type"]="نوع الجرد",
            ["SemiAnnual"]="الجرد نصف السنوي",
            ["Annual"]="الجرد السنوي",
            ["Increase"]="زيادة",
            ["Decrease"]="نقص",
            ["NoDifference"]="الأصناف المتطابقة",
            ["AfterOnly"]="صنف جديد بعد الجرد",
            ["BeforeOnly"]="أصناف ذات رصيد صفر بعد الجرد",
            ["PriceChanged"]="تغيير في سعر المستهلك",
            ["Offsetting"]="الأصناف المتقابلة",
            ["Doubled"]="الأصناف المضاعفة",
            ["All"]="الكل",
            ["WithoutUnit"]="بدون وحدة",
            ["Total"]="الإجمالي",
            ["Session"]="الجلسة",
            ["Search"]="بحث",
            ["Count"]="عدد الأصناف",
            ["Page"]="صفحة",
            ["Match"]="الأصناف المتطابقة",
            ["NewlyCounted"]="صنف جديد بعد الجرد",
            ["FullyDepleted"]="أصناف ذات رصيد صفر بعد الجرد",
            ["Title"]="تقرير نتائج مقارنة الجرد",
            ["No"]="#",
            ["Code"]="رقم الصنف",
            ["Name1"]="اسم الصنف",
            ["Name2"]="اسم الصنف الثاني",
            ["Category"]="التصنيف",
            ["Unit"]="الوحدة",
            ["BeforeQty"]="الكمية قبل الجرد",
            ["AfterQty"]="الكمية بعد الجرد",
            ["QtyDiff"]="فرق الكمية",
            ["QtyPercent"]="نسبة الفرق",
            ["BeforePrice"]="السعر قبل الجرد",
            ["AfterPrice"]="السعر بعد الجرد",
            ["BeforeValue"]="القيمة قبل الجرد",
            ["AfterValue"]="القيمة بعد الجرد",
            ["ValueDiff"]="فرق القيمة",
            ["Status"]="الحالة",
            ["Description"]="الوصف"
        };

        var en = new Dictionary<string,string>
        {
            ["Branch"]="Branch",
            ["Store"]="Warehouse",
            ["Date"]="Inventory Date",
            ["Generated"]="Generated At",
            ["Type"]="Inventory Type",
            ["SemiAnnual"]="Semi-Annual Inventory",
            ["Annual"]="Annual Inventory",
            ["Increase"]="Increase",
            ["Decrease"]="Decrease",
            ["NoDifference"]="Matching Items",
            ["AfterOnly"]="New Item After Inventory",
            ["BeforeOnly"]="Items with zero balance after inventory",
            ["PriceChanged"]="Consumer Price Changed",
            ["Offsetting"]="Offsetting Items",
            ["Doubled"]="Doubled Items",
            ["All"]="All",
            ["WithoutUnit"]="Without Unit",
            ["Total"]="Total",
            ["Session"]="Session",
            ["Search"]="Search",
            ["Count"]="Items",
            ["Page"]="Page",
            ["Match"]="Matching Items",
            ["NewlyCounted"]="New Item After Inventory",
            ["FullyDepleted"]="Items with zero balance after inventory",
            ["Title"]="Inventory Comparison Report",
            ["No"]="#",
            ["Code"]="Item Code",
            ["Name1"]="Item Name",
            ["Name2"]="Item Name 2",
            ["Category"]="Category",
            ["Unit"]="Unit",
            ["BeforeQty"]="Quantity Before",
            ["AfterQty"]="Quantity After",
            ["QtyDiff"]="Quantity Difference",
            ["QtyPercent"]="Difference %",
            ["BeforePrice"]="Price Before",
            ["AfterPrice"]="Price After",
            ["BeforeValue"]="Value Before",
            ["AfterValue"]="Value After",
            ["ValueDiff"]="Value Difference",
            ["Status"]="Status",
            ["Description"]="Description"
        };

        return (Ar(language) ? ar : en).GetValueOrDefault(key,key);
    }

    private async Task<IReadOnlyList<InventoryComparisonExportItem>> GetData(
        int sessionId,
        string? itemCode,
        string? itemName,
        int? categoryId,
        int? unitId,
        string? status,
        string sortBy,
        bool descending,
        CancellationToken ct, bool withoutUnit, string language)
    {
        return await _sender.Send(
            new GetInventoryComparisonExportQuery(
                sessionId,
                itemCode,
                itemName,
                categoryId,
                unitId,
                status,
                sortBy,
                descending, withoutUnit, language),
            ct);
    }

    private async Task<byte[]> ExportPairsAsync(int sessionId,string? itemCode,string? itemName,int? categoryId,int? unitId,string sortBy,bool descending,string language,CancellationToken ct,bool withoutUnit,string format){
        var query = new GetInventoryComparisonQuery(sessionId,itemCode,itemName,categoryId,unitId,withoutUnit,"Offsetting",1,0,sortBy,descending,true) { Language = language };
        var result = await _sender.Send(query,ct);
        var meta = await Metadata(sessionId,language,ct);
        var ar = Ar(language);
        var title = $"{T("Title",language)} — {meta.Type} {meta.Date.Year}";
        var fields = new List<(string Label,string Value)> {
            (T("Type",language),meta.Type), (T("Date",language),meta.Date.ToString("dd-MM-yyyy",System.Globalization.CultureInfo.InvariantCulture)),
            (T("Branch",language),meta.Branch), (T("Store",language),meta.Store),
            (ar?"نوع النتائج":"Result category",T("Offsetting",language))
        };
        if(!string.IsNullOrWhiteSpace(itemCode ?? itemName)) fields.Add((T("Search",language),itemCode ?? itemName ?? ""));
        if(withoutUnit) fields.Add((T("Unit",language),T("WithoutUnit",language)));
        else if(unitId.HasValue) fields.Add((T("Unit",language),unitId.Value.ToString()));
        if(categoryId.HasValue) fields.Add((T("Category",language),categoryId.Value.ToString()));
        var state=await SessionDataState(sessionId,ct);
        if(DashboardExportService.HasDataNotice(state))fields.Add((DashboardExportService.DataStateTitle(ar),DashboardExportService.DataStateText(state,ar)));
        return DashboardExportService.RenderPairComparison(result,format,ar,title,meta.Branch,fields,false);
    }

    public async Task<byte[]> ExportExcelAsync(
        int sessionId,
        string? itemCode,
        string? itemName,
        int? categoryId,
        int? unitId,
        string? status,
        string sortBy,
        bool descending,
        string language,
        CancellationToken cancellationToken, bool withoutUnit = false)
    {
        if (string.Equals(status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase))
            return await ExportPairsAsync(sessionId,itemCode,itemName,categoryId,unitId,sortBy,descending,language,cancellationToken,withoutUnit,"excel");

        var data = await GetData(
            sessionId,itemCode,itemName,categoryId,unitId,status,
            sortBy,descending,cancellationToken,withoutUnit,language);

        var meta = await Metadata(sessionId,language,cancellationToken);
        var title = $"{ReportTitle(status,language,itemCode ?? itemName,unitId,withoutUnit,categoryId)} — {meta.Type} {meta.Date.Year}";
        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add(
            Ar(language) ? "المقارنة" : "Comparison");

        var rtl = Ar(language);
        ws.RightToLeft = rtl;
        ws.ShowGridLines = false;
        ws.Style.Font.FontName = "Cairo";
        ws.Style.Font.FontSize = 14;
        ws.Style.Font.Bold = true;
        ws.Style.Font.FontColor = XLColor.Black;
        ws.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        const int colCount = 16;
        const string signedFormat = "+#,##0.##;-#,##0.##;0";
        const string qtyFormat = "#,##0.##;-#,##0.##;0";
        const string percentFormat = "0.##\"%\";-0.##\"%\"";
        const string currencyFormat = "#,##0.##;-#,##0.##;0";

        // --- Title banner ---
        using var logoStream = new MemoryStream(Logo());
        
        for(var r=1;r<=8;r++) ws.Row(r).Height = 28;
        ws.Cell(9,1).Value = title;
        ws.Range(9,1,9,colCount).Merge();
        ws.Cell(9,1).Style.Font.Bold = true;
        ws.Cell(9,1).Style.Font.FontSize = 18;
        ws.Cell(9,1).Style.Font.FontColor = XLColor.Black;
        ws.Cell(9,1).Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE8D5");
        ws.Cell(9,1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(9,1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        ws.Row(9).Height = 28;

        // --- Subtitle: item count + generated timestamp ---
        var state=await SessionDataState(sessionId,cancellationToken);
        var subtitle = Ar(language)
            ? $"عدد المواد: {data.Count}    |    تاريخ الإنشاء: {DateTime.Now:yyyy-MM-dd HH:mm}"
            : $"Items: {data.Count}    |    Generated: {DateTime.Now:yyyy-MM-dd HH:mm}";
        ws.Cell(10,1).Value = $"{T("Branch",language)}: {meta.Branch} | {T("Store",language)}: {meta.Store} | {T("Date",language)}: {meta.Date:yyyy-MM-dd} | {T("Type",language)}: {meta.Type}";
        ws.Cell(12,1).Value = !DashboardExportService.HasDataNotice(state) ? subtitle : subtitle+"\n"+DashboardExportService.DataStateTitle(rtl)+": "+DashboardExportService.DataStateText(state,rtl);
        ws.Range(12,1,12,colCount).Merge();
        ws.Row(10).Height = 32;
        ws.Row(12).Height = !DashboardExportService.HasDataNotice(state) ? 22 : 48;
        ws.Cell(12,1).Style.Alignment.WrapText=true;
        if(DashboardExportService.HasDataNotice(state)) ws.Cell(12,1).Style.Fill.BackgroundColor=XLColor.FromHtml(InventoryPdfLayout.HighlightGreen);
        ws.Range(10,1,10,colCount).Merge();
        ws.Cell(10,1).Style.Font.Bold = true;
        ws.Cell(10,1).Style.Alignment.WrapText = true;
        ws.Cell(10,1).Style.Font.FontColor = XLColor.Black;
        ws.Cell(10,1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        // --- Header row ---
        var headers = new[]
        {
            "No","Code","Name1","Name2","Category","Unit",
            "BeforeQty","AfterQty","QtyDiff","QtyPercent",
            "BeforePrice","AfterPrice","BeforeValue","AfterValue",
            "ValueDiff","Status"
        };

        ws.Cell(11,1).Value = FilterInfo(sessionId,itemCode,itemName,categoryId,unitId,status,withoutUnit,language,data.Count);
        ws.Range(11,1,11,colCount).Merge();
        ws.Row(11).Height = 24;
        const int headerRow = 13;

        for(var i=0;i<headers.Length;i++)
        {
            var cell = ws.Cell(headerRow,i+1);
            cell.Value = T(headers[i],language);
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#5F844F");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.Black;
            cell.Style.Border.InsideBorderColor = XLColor.Black;
        }
        ws.Row(headerRow).Height = 52;

        // --- Data rows ---
        var row = headerRow + 1;
        var number = 1;
        decimal beforeValueTotal = 0, afterValueTotal = 0, valueDiffTotal = 0;

        foreach(var x in data)
        {
            ws.Cell(row,1).Value = number++;
            ws.Cell(row,2).Value = x.ItemCode;
            ws.Cell(row,3).Value = x.ItemName1;
            ws.Cell(row,4).Value = x.ItemName2 ?? "";
            ws.Cell(row,5).Value = x.CategoryName;
            ws.Cell(row,6).Value = x.UnitName;
            ws.Cell(row,7).Value = x.QuantityBefore;
            ws.Cell(row,8).Value = x.QuantityAfter;
            ws.Cell(row,9).Value = x.QuantityDifference;
            ws.Cell(row,10).Value = x.DifferencePercentage;
            ws.Cell(row,11).Value = x.ConsumerPriceBefore;
            ws.Cell(row,12).Value = x.ConsumerPriceAfter;
            ws.Cell(row,13).Value = x.BeforeValue;
            ws.Cell(row,14).Value = x.AfterValue;
            ws.Cell(row,15).Value = x.ValueDifference;
            // Translate known status codes (Increase/Decrease/Match/...)
            // to the user's language; T() falls back to the raw value
            // for anything not in the dictionary, so this is always safe.
            ws.Cell(row,16).Value = T(x.Status,language);

            ws.Cell(row,7).Style.NumberFormat.Format = qtyFormat;
            ws.Cell(row,8).Style.NumberFormat.Format = qtyFormat;
            ws.Cell(row,9).Style.NumberFormat.Format = signedFormat;
            ws.Cell(row,10).Style.NumberFormat.Format = percentFormat;
            ws.Cell(row,11).Style.NumberFormat.Format = currencyFormat;
            ws.Cell(row,12).Style.NumberFormat.Format = currencyFormat;
            ws.Cell(row,13).Style.NumberFormat.Format = currencyFormat;
            ws.Cell(row,14).Style.NumberFormat.Format = currencyFormat;
            ws.Cell(row,15).Style.NumberFormat.Format = signedFormat;

            // Color quantity/value diffs by sign so gains/losses are
            // visible at a glance without reading every number.
            ColorBySign(ws.Cell(row,9), x.QuantityDifference);
            ColorBySign(ws.Cell(row,15), x.ValueDifference);

            // Status badge: colored fill on the status cell itself,
            // matching the same palette used across the dashboard.
            var (fill, font) = StatusColors(x.Status);
            var statusCell = ws.Cell(row,16);
            statusCell.Style.Fill.BackgroundColor = fill;
            statusCell.Style.Font.FontColor = font;
            statusCell.Style.Font.Bold = true;
            statusCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Thin grid + light zebra striping for readability across
            // wide rows, without fighting the status badge color.
            var stripe = number % 2 == 0
                ? XLColor.FromHtml("#F3F7F0")
                : XLColor.White;

            for(var c=1;c<=colCount;c++)
            {
                var cell = ws.Cell(row,c);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.Black;
                if(c != 9 && c != 15 && c != 16)
                    cell.Style.Fill.BackgroundColor = stripe;
            }

            beforeValueTotal += x.BeforeValue ?? 0;
            afterValueTotal += x.AfterValue ?? 0;
            valueDiffTotal += (x.AfterValue ?? 0m) - (x.BeforeValue ?? 0m);

            row++;
        }

        // --- Totals row ---
        var totalsRow = row;
        ws.Cell(totalsRow,6).Value = Ar(language) ? "الإجمالي" : "Total";
        ws.Cell(totalsRow,7).Value = data.Sum(x => x.QuantityBefore ?? 0m);
        ws.Cell(totalsRow,8).Value = data.Sum(x => x.QuantityAfter ?? 0m);
        ws.Cell(totalsRow,9).Value = data.Sum(x => (x.QuantityAfter ?? 0m)-(x.QuantityBefore ?? 0m));
        ws.Cell(totalsRow,11).Value = data.Sum(x => x.ConsumerPriceBefore ?? 0m);
        ws.Cell(totalsRow,12).Value = data.Sum(x => x.ConsumerPriceAfter ?? 0m);
        for(var c=7;c<=8;c++) ws.Cell(totalsRow,c).Style.NumberFormat.Format=qtyFormat;
        ws.Cell(totalsRow,9).Style.NumberFormat.Format=signedFormat;
        for(var c=11;c<=12;c++) ws.Cell(totalsRow,c).Style.NumberFormat.Format=currencyFormat;
        ws.Cell(totalsRow,13).Value = beforeValueTotal;
        ws.Cell(totalsRow,14).Value = afterValueTotal;
        ws.Cell(totalsRow,15).Value = valueDiffTotal;

        var totalsRange = ws.Range(totalsRow,6,totalsRow,15);
        totalsRange.Style.Font.Bold = true;
        totalsRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE8D5");
        totalsRange.Style.Border.TopBorder = XLBorderStyleValues.Double;
        ws.Cell(totalsRow,13).Style.NumberFormat.Format = currencyFormat;
        ws.Cell(totalsRow,14).Style.NumberFormat.Format = currencyFormat;
        ws.Cell(totalsRow,15).Style.NumberFormat.Format = signedFormat;
        ColorBySign(ws.Cell(totalsRow,15), valueDiffTotal);

        // --- Layout: Excel table, scrolling and widths ---
        var dataRange = ws.Range(headerRow,1,Math.Max(headerRow,row-1),colCount);
        if(row > headerRow + 1){
            var table = dataRange.CreateTable("ComparisonResults");
            table.Theme = XLTableTheme.None;
            table.ShowAutoFilter = true;
        } else {
            dataRange.SetAutoFilter();
        }

        // No frozen panes: the report banner scrolls with the sheet.
        ws.Range(headerRow+1,3,Math.Max(headerRow+1,row-1),6).Style.Alignment.WrapText = true;

        var widths = new (int Col,double Width)[]
        {
            (1,6),(2,14),(3,26),(4,22),(5,16),(6,12),
            (7,17),(8,17),(9,17),(10,14),
            (11,18),(12,18),(13,23),(14,23),
            (15,23),(16,21),
        };
        foreach(var (col,width) in widths)
            ws.Column(col).Width = width;

        var totalPixels = widths.Sum(x => (int)Math.Round(x.Width * 7 + 5));
        var logoWidth=Math.Min(1000,totalPixels-16);
        var offset = Math.Max(0,(totalPixels - logoWidth)/2);
        var anchor = 1;
        foreach(var (_,width) in widths){
            var pixels = (int)Math.Round(width * 7 + 5);
            if(offset < pixels) break;
            offset -= pixels; anchor++;
        }
        ws.AddPicture(logoStream).MoveTo(ws.Cell(1,anchor),offset,4).WithSize(logoWidth,(int)Math.Round(logoWidth*477d/1774d));
        using var stream = new MemoryStream();
        InventoryPrintExcel.Apply(workbook);workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void ColorBySign(IXLCell cell, decimal? value)
    {
        cell.Style.Font.FontColor = XLColor.Black;
        cell.Style.Font.Bold = true;
        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(value < 0 ? "#FFD2D2" : value > 0 ? "#C7EAD1" : InventoryPdfLayout.HighlightYellow);
    }

    private static (XLColor Fill,XLColor Font) StatusColors(string status) =>
        status switch
        {
            "Increase" => (XLColor.FromHtml("#E2EFDA"), XLColor.FromHtml("#1E7A34")),
            "Decrease" => (XLColor.FromHtml("#FCE4E4"), XLColor.FromHtml("#C00000")),
            "Match" or "NoDifference" => (XLColor.FromHtml("#EDEDED"), XLColor.FromHtml("#595959")),
            "NewlyCounted" or "AfterOnly" => (XLColor.FromHtml("#DCE8D5"), XLColor.FromHtml("#3F6133")),
            "FullyDepleted" or "BeforeOnly" => (XLColor.FromHtml("#FCEACD"), XLColor.FromHtml("#B25E00")),
            _ => (XLColor.White, XLColor.Black)
        };

    public async Task<byte[]> ExportPdfAsync(
        int sessionId,
        string? itemCode,
        string? itemName,
        int? categoryId,
        int? unitId,
        string? status,
        string sortBy,
        bool descending,
        string language,
        CancellationToken cancellationToken, bool withoutUnit = false)
    {
        if (string.Equals(status?.Trim(), "Offsetting", StringComparison.OrdinalIgnoreCase))
            return await ExportPairsAsync(sessionId,itemCode,itemName,categoryId,unitId,sortBy,descending,language,cancellationToken,withoutUnit,"pdf");

        var data = await GetData(
            sessionId,itemCode,itemName,categoryId,unitId,status,
            sortBy,descending,cancellationToken,withoutUnit,language);

        var meta = await Metadata(sessionId,language,cancellationToken);
        var title = $"{T("Title",language)} — {meta.Type} {meta.Date.Year}";
        var state=await SessionDataState(sessionId,cancellationToken);
        QuestPDF.Settings.License = LicenseType.Community;
        InventoryPdfLayout.EnsureFont();

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                if(Ar(language)) page.ContentFromRightToLeft();
                page.Margin(20);
                page.DefaultTextStyle(x =>
                    x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(13.5f).FontColor(Colors.Black).Bold());

                InventoryPdfLayout.Frame(page);
                page.Header().Column(col => InventoryPdfLayout.Header(col,Logo(true),title,
                    InventoryPdfLayout.BranchHeading(meta.Branch,Ar(language))));

                page.Content().Column(content => {
                var ar = Ar(language);
                var fields = new List<(string Label,string Value)> {
                    (T("Type",language),meta.Type), (T("Date",language),meta.Date.ToString("dd-MM-yyyy",System.Globalization.CultureInfo.InvariantCulture)),
                    (T("Store",language),meta.Store), (ar?"مجموع الأصناف":"Total items",InventoryPdfLayout.Number(data.Count))
                };
                fields.Add((ar?"نوع المقارنة":"Comparison type",string.IsNullOrWhiteSpace(status)||status=="All"?(ar?"جميع الحالات":"All statuses"):T(status,language)));
                var search = itemCode ?? itemName;
                if(!string.IsNullOrWhiteSpace(search)) fields.Add((T("Search",language),search));
                if(withoutUnit) fields.Add((T("Unit",language),T("WithoutUnit",language)));
                else if(unitId.HasValue) fields.Add((T("Unit",language),unitId.Value.ToString()));
                if(categoryId.HasValue) fields.Add((T("Category",language),categoryId.Value.ToString()));
                InventoryPdfLayout.InventoryInfo(content,ar?"معلومات الجرد":"Inventory information",fields.ToArray());
                if(DashboardExportService.HasDataNotice(state))content.Item().PaddingVertical(5).Text(t=>t.Span(DashboardExportService.DataStateTitle(ar)+": "+DashboardExportService.DataStateText(state,ar)).FontSize(15).Bold().FontColor(Colors.Black).BackgroundColor(InventoryPdfLayout.HighlightGreen));
                content.Item().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(c => {
                        // Reserve enough space for prices, values, item codes and status.
                        foreach(var width in new float[]{20,79,130,100,90,43,48,48,48,53,65,65,83,83,83,100})
                            c.RelativeColumn(width);
                    });

                    table.Header(header => {
                    foreach(var h in new[]
                    {
                        "No","Code","Name1","Name2","Category","Unit",
                        "BeforeQty","AfterQty","QtyDiff","QtyPercent",
                        "BeforePrice","AfterPrice","BeforeValue","AfterValue",
                        "ValueDiff","Status"
                    })
                        InventoryPdfLayout.TableHeader(header.Cell()).Text(T(h,language)).Bold().FontColor(Colors.Black).FontSize(13.5f);
                    });

                    var n = 1;

                    foreach(var x in data)
                    {
                        var alternate = n % 2 == 0;
                        void RowCell(string value) => Cell(table,value,alternate: alternate);
                        void RowNumber(string value) => Cell(table,value,alternate: alternate,numeric:true);
                        RowNumber(n++.ToString());
                        RowCell(x.ItemCode);
                        RowCell(x.ItemName1);
                        RowCell(x.ItemName2 ?? "");
                        RowCell(x.CategoryName);
                        RowCell(x.UnitName);
                        RowNumber(x.QuantityBefore.HasValue ? InventoryPdfLayout.Number(x.QuantityBefore.Value) : "");
                        RowNumber(x.QuantityAfter.HasValue ? InventoryPdfLayout.Number(x.QuantityAfter.Value) : "");
                        RowNumber(x.QuantityDifference.HasValue ? InventoryPdfLayout.SignedNumber(x.QuantityDifference.Value) : "");
                        RowNumber(x.DifferencePercentage.HasValue ? InventoryPdfLayout.SignedNumber(x.DifferencePercentage.Value) + "%" : "");
                        RowNumber(x.ConsumerPriceBefore.HasValue ? InventoryPdfLayout.Number(x.ConsumerPriceBefore.Value) : "");
                        RowNumber(x.ConsumerPriceAfter.HasValue ? InventoryPdfLayout.Number(x.ConsumerPriceAfter.Value) : "");
                        RowNumber(x.BeforeValue.HasValue ? InventoryPdfLayout.Number(x.BeforeValue.Value) : "");
                        RowNumber(x.AfterValue.HasValue ? InventoryPdfLayout.Number(x.AfterValue.Value) : "");
                        RowNumber(x.ValueDifference.HasValue ? InventoryPdfLayout.SignedNumber(x.ValueDifference.Value) : "");
                        RowCell(T(x.Status,language));
                    }
                });

                content.Item().PaddingTop(12).ShowEntire().Column(summary => {
                    var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
                    string Num(decimal value) => InventoryPdfLayout.Number(value);
                    var metrics = new (string Label,string Value)[]{
                        (Ar(language)?"مجموع الأصناف":"Total items",data.Count.ToString("N0",culture)),
                        (T("BeforeQty",language),Num(data.Sum(x=>x.QuantityBefore??0m))),
                        (T("AfterQty",language),Num(data.Sum(x=>x.QuantityAfter??0m))),
                        (Ar(language)?"مجموع أسعار المستهلك قبل الجرد":"Sum of consumer prices before",Num(data.Sum(x=>x.ConsumerPriceBefore??0m))),
                        (Ar(language)?"مجموع أسعار المستهلك بعد الجرد":"Sum of consumer prices after",Num(data.Sum(x=>x.ConsumerPriceAfter??0m))),
                        (T("BeforeValue",language),Num(data.Sum(x=>x.BeforeValue??0m))),
                        (T("AfterValue",language),Num(data.Sum(x=>x.AfterValue??0m))),
                        (T("ValueDiff",language),InventoryPdfLayout.SignedNumber(data.Sum(x=>(x.AfterValue??0m)-(x.BeforeValue??0m))))
                    };
                    summary.Item().Background(InventoryPdfLayout.SectionColor).Padding(7).AlignCenter()
                        .Text(Ar(language)?"إجماليات النتائج المفلترة (القيم والأسعار بالدينار العراقي)":"Filtered totals (prices and values in IQD)").Bold().FontSize(14);
                    summary.Item().Table(t => {
                        t.ColumnsDefinition(cols => { for(var i=0;i<4;i++) cols.RelativeColumn(); });
                        foreach(var metric in metrics){
                            t.Cell().Border(0.5f).BorderColor(InventoryPdfLayout.BorderColor).PaddingVertical(6).PaddingHorizontal(5).Column(col => {
                                col.Item().AlignCenter().Text(metric.Label).FontSize(13.5f).Bold();
                                InventoryPdfLayout.MetricText(col.Item().PaddingTop(3).AlignCenter(),metric.Value,metric.Label,14);
                            });
                        }
                    });
                });
                });
                InventoryPdfLayout.Footer(page.Footer(),InventoryPdfLayout.FooterDate(DateTimeOffset.UtcNow,Ar(language)),T("Page",language),Ar(language)?"من":"of",Ar(language)?"شعبة الحاسبة و التدقيق":"Computer and Audit Division");
            });
        });

        return document.GeneratePdf();
    }

    private static void Cell(
        TableDescriptor table,
        string text,
        bool bold = false, bool alternate = false, bool numeric = false)
    {
        var cell = InventoryPdfLayout.TableBody(table.Cell(),alternate);
        if(numeric){cell.ContentFromLeftToRight().Height(24).ScaleToFit().AlignCenter().Text(text).FontColor(Colors.Black).FontSize(13.5f).Bold();return;}

        if(bold)
            cell.Text(text).Bold();
        else
            cell.Text(text).FontColor(Colors.Black).FontSize(13.5f).Bold();
    }
}