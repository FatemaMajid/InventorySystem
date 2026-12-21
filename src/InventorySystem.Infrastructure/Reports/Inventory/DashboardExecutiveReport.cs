using System.Globalization;
using System.Text;
using System.Text.Json;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using MediatR;
using QuestPDF.Fluent;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService
{
    // Executive-only section outlines: stronger contrast for printed reports.
    private const string ExecutiveSectionBorder = "#34473A";
    private const float ExecutiveSectionBorderWidth = 1.05f;
    public async Task<byte[]> ExportExecutiveAsync(int sessionId,string language,CancellationToken ct){
        var ar=Ar(language);
        var d=await _sender.Send(new GetInventoryDashboardQuery(sessionId),ct);
        var names=await Names(sessionId,ar,ct);
        var details=await LoadDetails(sessionId,ct);
        var totals=Json(new {
            count=d.Summary.TotalItems,
            quantityBefore=d.InventoryQuantity.TotalQuantityBefore,quantityAfter=d.InventoryQuantity.TotalQuantityAfter,
            quantityIncrease=d.InventoryQuantity.QuantityIncrease,quantityDecrease=d.InventoryQuantity.QuantityDecrease,
            valueBefore=d.Financial.TotalValueBefore,valueAfter=d.Financial.TotalValueAfter,valueDifference=d.Financial.TotalDifference,
            valueIncrease=details.Sum(x=>Math.Max(0m,x.ValueDelta)),valueDecrease=details.Sum(x=>Math.Max(0m,-x.ValueDelta))
        });
        var notes=HasDataNotice(d.Session.DataState)?new[]{names.Branch+" — "+names.Store+": "+DataStateText(d.Session.DataState,ar)}:Array.Empty<string>();
        return ExecutivePdf(ar,d.Session.InventoryDate.Year,Label(d.Session.InventoryType,ar),Date(d.Session.InventoryDate).Replace('/','-'),names,1,1,totals,Json(d.CategoryTotals!),new[]{(names.Store,totals)},notes);
    }

    private async Task<byte[]> ConsolidatedExecutiveAsync(GetConsolidatedDashboardQuery query,JsonElement result,bool ar,CancellationToken ct){
        var names=await ScopeNames(query,ar,ct);
        var sessions=result.GetProperty("sessions").EnumerateArray().ToArray();
        var branches=result.GetProperty("branches").EnumerateArray().ToArray();
        var dates=sessions.Select(x=>x.GetProperty("inventoryDate").GetDateTime().Date).OrderBy(x=>x).ToArray();
        var range=dates.Length==0?"—":dates[0]==dates[^1]?Date(dates[0]):Date(dates[0])+" — "+Date(dates[^1]);
        var locations=(query.IsSingleBranch?sessions:branches).Select(x=>(ReadName(x,query.IsSingleBranch?"storeName":"branchName",ar),x.GetProperty("totals"))).ToArray();
        var notes=ScopeStateRows(sessions,ar).Select(x=>string.Join(" — ",x.Select(v=>v?.ToString()??""))).ToArray();
        return ExecutivePdf(ar,query.Year,ScopeType(query,ar),range.Replace('/','-'),names,branches.Length,sessions.Length,result.GetProperty("totals"),result.GetProperty("categories"),locations,notes);
    }

    private static byte[] ExecutivePdf(bool ar,int year,string type,string dates,(string Branch,string Store) names,int branches,int sessions,JsonElement totals,JsonElement categories,(string Label,JsonElement Totals)[] locations,string[] notes){
        decimal V(string key)=>totals.GetProperty(key).GetDecimal();
        decimal C(string key)=>categories.GetProperty(key).GetProperty("count").GetDecimal();
        string L(string a,string e)=>ar?a:e;
        string Signed(decimal n)=>SignedAmount(n);
        var count=V("count"); var match=C("match");
        var quantityNet=V("quantityAfter")-V("quantityBefore");var net=V("valueDifference");
        var status=new List<(string Name,decimal Count,string Color)>{
            (T("Match",ar),match,"#477653"),(T("Increase",ar),C("increase"),"#8DB59A"),
            (T("Decrease",ar),C("decrease"),"#AB3D45"),(T("NewlyCounted",ar),C("newlyCounted"),"#6589A5"),
            (T("FullyDepleted",ar),C("fullyDepleted"),"#C59A50")};
        var remaining=count-status.Sum(x=>x.Count);
        if(remaining>0) status.Add((L("غير مصنفة","Unclassified"),remaining,"#9CA3AF"));
        var money=L("د.ع","IQD");
        QuestPDF.Settings.License=LicenseType.Community;InventoryPdfLayout.EnsureFont();
        // Rev11.4: a single A4 landscape format and fixed physical header/footer.
        // Keep the chart page scale fixed; only unusually long comparison tables may need a smaller body scale.
        const float headerScale=.70f, firstScale=.70f;
        var scales=new[]{.69f,.66f,.63f,.60f,.57f};
        byte[] Render(float secondScale,int onlyPart=0,bool flowNotes=false)=>Document.Create(root=>{
            for(var part=1;part<=2;part++){
                if(onlyPart!=0 && onlyPart!=part) continue;
                var section=part;
                var scale=section==1?firstScale:secondScale;
                root.Page(page=>{
            page.Size(PageSizes.A4.Landscape());page.Margin(18);if(ar)page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(13).FontColor(Colors.Black).Bold());
            InventoryPdfLayout.Frame(page);
            // Header is outside the body scale: same size on every page and for every scope.
            page.Header().Scale(headerScale).Column(c=>{
                c.Spacing(3);
                c.Item().Column(header=>{
                    header.Spacing(3);
                    header.Item().AlignCenter().Width(555).Height(48).Image(Logo(true)).FitUnproportionally();
                    // The central chamfered ribbon follows the approved mockup; the
                    // side rules are separate from the pale green title background.
                    header.Item().ContentFromLeftToRight().Row(ribbon=>{
                        ribbon.RelativeItem().AlignMiddle().Height(1.3f).Background("#38764C");
                        ribbon.ConstantItem(645).Height(37).Layers(layers=>{
                            // FitWidth honors the SVG aspect ratio even with preserveAspectRatio=none.
                            // Match the intrinsic SVG width to the actual ribbon width and leave
                            // one point of vertical slack inside the 37pt Layers container.
                            var ribbonWidth=645;
                            layers.PrimaryLayer().Svg(ExecutiveTitleRibbonSvg(ribbonWidth));
                            var title=layers.Layer().AlignCenter().AlignMiddle().Width(615).Height(35).ScaleToFit().AlignCenter().AlignMiddle();
                            if(ar)title=title.ContentFromRightToLeft();
                            title.Text(L("التقرير الإداري المختصر لنتائج الجرد ","Executive Inventory Report ")+year).FontSize(29).Bold().FontColor(Colors.Black);
                        });
                        ribbon.RelativeItem().AlignMiddle().Height(1.3f).Background("#38764C");
                    });
                });
                c.Item().BorderBottom(1).BorderColor("#"+Blue).PaddingBottom(3).Row(row=>{
                    ScopeField(row.RelativeItem(2),L("الفرع","Branch"),names.Branch,InventoryPdfLayout.HighlightYellow);
                    ScopeField(row.RelativeItem(1.5f),L("المستودع","Store"),names.Store,InventoryPdfLayout.HighlightOrange);
                    ScopeField(row.RelativeItem(),L("نوع الجرد","Inventory type"),type,InventoryPdfLayout.HighlightYellow);
                    ScopeField(row.RelativeItem(1.4f),L("تاريخ الجرد","Inventory date"),dates,null);
                    ScopeField(row.RelativeItem(),L("الفروع / الجلسات","Branches / sessions"),N(branches)+" / "+N(sessions),null);
                });
                // Reserve the same header height for all types, including combined inventory.
                c.Item().Height(19).ScaleToFit().AlignCenter().AlignMiddle().Text(type==CombinedTypeLabel(ar)?CombinedNotice(ar):" ").FontSize(12).Bold().FontColor(Colors.Black);
            });
            var body = page.Content().PaddingTop(3);
            if (section == 1 || !flowNotes)
                body = body.ShowEntire();
            body.Scale(scale).Column(c=>{
                c.Spacing(3);
                if(section==1){
                c.Item().Row(row=>{
                    row.Spacing(5);
                    Kpi(row.RelativeItem(),L("إجمالي الأصناف","Total items"),N(count),null);
                    Kpi(row.RelativeItem(),L("نسبة التطابق","Matching items (%)"),count==0?"—":P(100m*match/count),null);
                    Kpi(row.RelativeItem(),L("صافي فرق الكمية","Net quantity difference"),Signed(quantityNet),InventoryPdfLayout.HighlightYellow);
                    Kpi(row.RelativeItem(1.6f),L("صافي فرق القيمة (د.ع)","Net value difference (IQD)"),Signed(net),InventoryPdfLayout.HighlightOrange);
                });
                c.Item().Row(row=>{
                    row.Spacing(6);
                    row.RelativeItem(1.15f).Border(ExecutiveSectionBorderWidth).BorderColor(ExecutiveSectionBorder).Padding(5).Column(panel=>{
                        panel.Item().Height(36).ScaleToFit().AlignCenter().Text(L("حالة الأصناف","Item status")).FontSize(19).Bold();
                        panel.Item().AlignCenter().Width(160).Height(160).Layers(layers=>{
                            layers.PrimaryLayer().Svg(StatusDonut(status.Select(x=>(x.Count,x.Color)).ToArray()));
                            layers.Layer().AlignCenter().AlignMiddle().Width(102).Column(center=>{
                                center.Item().Height(35).ScaleToFit().AlignCenter().Text(N(count)).FontSize(32).Bold().FontColor(Colors.Black);
                                center.Item().Height(20).ScaleToFit().AlignCenter().Text(L("إجمالي الأصناف","Total items")).FontSize(16).Bold().FontColor(Colors.Black);
                            });
                        });
                        foreach(var entry in status){
                            panel.Item().Height(27).PaddingVertical(0.5f).Row(line=>{
                                line.ConstantItem(9).AlignMiddle().Height(9).Background(entry.Color);
                                line.RelativeItem().PaddingHorizontal(2).ScaleToFit().AlignMiddle().Text(text =>
                                {
                                    text.Span(entry.Name).FontSize(15).Bold().FontColor(Colors.Black);
                                });
                                line.ConstantItem(60).ScaleToFit().AlignMiddle().ContentFromLeftToRight().AlignCenter().Text(N(entry.Count)).FontSize(17).Bold().FontColor(Colors.Black);
                                line.ConstantItem(60).ScaleToFit().AlignMiddle().ContentFromLeftToRight().AlignCenter().Text(count==0?"—":P(100m*entry.Count/count)).FontSize(17).Bold().FontColor(Colors.Black);
                            });
                        }
                    });
                    row.RelativeItem(2.35f).Element(x=>ExecutiveVarianceDonut(x,totals,locations,ar,(841.89f-36f-6f*firstScale)/firstScale*2.35f/3.5f-22f,L("تحليل الفروقات المالية (د.ع)","Financial variance analysis (IQD)"),L("صافي الفرق","Net difference"),money));
                });
                // Rev11.1: inventory totals belong with the charts on page one.
                c.Item().Table(t=>{
                    var weights = new[] { 1.3f, 1f, 1f, 1f, 1f, 1f };
                    var widths = weights.Select(weight => (841.89f - 36f) / scale * weight / weights.Sum()).ToArray();
                    t.ColumnsDefinition(cols => { foreach (var width in widths) cols.RelativeColumn(width); });
                    var cellIndex = 0;
                    void Cell(string text,bool header=false,string? highlight=null){
                        var cell = t.Cell().Background(header ? InventoryPdfLayout.SectionColor : Colors.White)
                            .Border(ExecutiveSectionBorderWidth).BorderColor(ExecutiveSectionBorder)
                            .PaddingHorizontal(3).PaddingVertical(2);
                        var width = widths[cellIndex++ % widths.Length] - 8f;
                        PdfTableLayout.DrawFixed(cell, text, width, 28f, header ? 13f : 15f,
                            numeric: !header, highlight: highlight);
                    }
                    foreach(var header in new[]{L("ملخص المخزون","Inventory totals"),L("قبل الجرد","Before"),L("بعد الجرد","After"),L("الزيادة","Increase"),L("النقص","Decrease"),L("صافي الفرق","Net difference")})Cell(header,true);
                    Cell(L("الكميات","Quantity"),true);Cell(N(V("quantityBefore")));Cell(N(V("quantityAfter")));Cell(DirectionalAmount(V("quantityIncrease"),1),highlight:InventoryPdfLayout.HighlightGreen);Cell(DirectionalAmount(V("quantityDecrease"),-1),highlight:"#F8D9D9");Cell(Signed(quantityNet),highlight:InventoryPdfLayout.HighlightYellow);
                    Cell(L("القيمة (د.ع)","Value (IQD)"),true);Cell(N(V("valueBefore")));Cell(N(V("valueAfter")));Cell(DirectionalAmount(V("valueIncrease"),1),highlight:InventoryPdfLayout.HighlightGreen);Cell(DirectionalAmount(V("valueDecrease"),-1),highlight:"#F8D9D9");Cell(Signed(net),highlight:InventoryPdfLayout.HighlightOrange);
                });
                c.Item().Height(28).ContentFromLeftToRight().Row(row=>{
                    var ratio=row.RelativeItem().ScaleToFit().AlignLeft();
                    if(ar)ratio=ratio.ContentFromRightToLeft();
                    ratio.Text(L("نسبة فرق القيمة: ","Net value variance: ")+PercentOrDash(Ratio(net,V("valueBefore"))*100m)).FontSize(13).Bold().FontColor(Colors.Black);
                    var gross=row.RelativeItem(2.4f).ScaleToFit().AlignCenter();
                    if(ar)gross=gross.ContentFromRightToLeft();
                    gross.Text(L("إجمالي الفروقات المالية المطلقة: ","Gross financial variances: ")+N(V("valueIncrease")+V("valueDecrease"))+" "+money).FontSize(13).Bold().FontColor(Colors.Black);
                    row.RelativeItem(); // symmetric spacer keeps the absolute variance in the physical center
                });
                } else {
                c.Item().Height(26).ScaleToFit().Text(L("المقارنة — الفرع / المستودع","Comparison — Branch / Warehouse")).FontSize(15).Bold().FontColor(Colors.Black);
                c.Item().Table(t=>{
                    var weights = new[] { 1.35f, .8f, .8f, .8f, .8f, 1.3f, 1.3f, 1.3f };
                    var widths = weights.Select(weight => (841.89f - 36f) / scale * weight / weights.Sum()).ToArray();
                    t.ColumnsDefinition(cols => { foreach (var width in widths) cols.RelativeColumn(width); });
                    var cellIndex = 0;
                    void Cell(string text,bool heading=false,bool total=false,bool netColumn=false,bool numeric=false,decimal netValue=0m){
                        // Rev11.2: only the signed amount receives a directional text highlight; the total keeps its green row background and has no text highlight.
                        var fill=heading?InventoryPdfLayout.SectionColor:total?"#E4EBDD":Colors.White;
                        var cell = t.Cell().Background(fill).Border(.8f).BorderColor(ExecutiveSectionBorder)
                            .PaddingHorizontal(2).PaddingVertical(.5f);
                        var width = widths[cellIndex++ % widths.Length] - 6f;
                        var highlight = netColumn && !heading && !total ? NetComparisonHighlight(netValue) : null;
                        PdfTableLayout.DrawFixed(cell, text, width, heading ? 36f : total ? 28f : locations.Length <= 7 ? 44f : 24f,
                            heading ? 15f : total && netColumn ? 19f : 15f, numeric, highlight);
                    }
                    var fields=new[]{"quantityBefore","quantityAfter","quantityIncrease","quantityDecrease","valueBefore","valueAfter","valueDifference"};
                    foreach(var h in new[]{L("الفرع / المستودع","Branch / Warehouse"),L("الكمية قبل","Qty before"),L("الكمية بعد","Qty after"),L("الكمية الزائدة","Qty increase"),L("الكمية الناقصة","Qty decrease"),L("القيمة قبل","Value before"),L("القيمة بعد","Value after"),L("صافي الفرق المالي","Net value variance")})Cell(h,true);
                    foreach(var location in locations){Cell(location.Label);foreach(var key in fields){var v=location.Totals.GetProperty(key).GetDecimal();Cell(ComparisonAmount(key,v),netColumn:key=="valueDifference",numeric:true,netValue:v);}}
                    Cell(L("الإجمالي","Total"),total:true);foreach(var key in fields){var v=V(key);Cell(ComparisonAmount(key,v),total:true,netColumn:key=="valueDifference",numeric:true,netValue:v);}
                });
                c.Item().Height(29).ScaleToFit().Text(L("مؤشرات تستدعي التدقيق","Audit indicators")).FontSize(19).Bold().FontColor(Colors.Black);
                c.Item().Row(row=>{
                    row.Spacing(5);
                    foreach(var item in new[]{("priceChanged",L("تغير سعر المستهلك","Consumer price changed")),("offsetting",L("الأصناف المتقابلة","Offsetting items")),("doubled",L("الأصناف المضاعفة","Doubled items")),("unitNotDefined",L("وحدة غير معرفة","Undefined unit"))})
                        Kpi(row.RelativeItem(),item.Item2,N(C(item.Item1)),C(item.Item1)>0?InventoryPdfLayout.HighlightYellow:null,audit:true);
                });
                ExecutiveInventoryNotes(c, notes, ar);
                } // page 2: location comparison, indicators, notes
            });
            page.Footer().BorderTop(0.75f).BorderColor(InventoryPdfLayout.FrameColor).PaddingTop(4).ContentFromLeftToRight().Row(row=>{
                var left=row.RelativeItem().AlignLeft();
                if(ar) left=left.ContentFromRightToLeft();
                left.Text(ar?Division(ar):InventoryPdfLayout.FooterDate(DateTimeOffset.UtcNow,ar)).FontSize(11).Bold().FontColor(Colors.Black);
                var center=row.RelativeItem().AlignCenter();
                if(ar) center=center.ContentFromRightToLeft();
                center.DefaultTextStyle(x=>x.FontSize(11).Bold().FontColor(Colors.Black)).Text(t=>{t.Span(L("صفحة ","Page "));t.CurrentPageNumber();t.Span(L(" من "," of "));t.TotalPages();});
                var right=row.RelativeItem().AlignRight();
                if(ar) right=right.ContentFromRightToLeft();
                right.Text(ar?InventoryPdfLayout.FooterDate(DateTimeOffset.UtcNow,ar):Division(ar)).FontSize(11).Bold().FontColor(Colors.Black);
            });
                });
            }
        }).GeneratePdf();
        float? SelectScale(int part)
        {
            foreach (var candidate in scales)
            {
                try { _ = Render(candidate, part); return candidate; }
                catch (DocumentLayoutException) { /* Try the next readable scale. */ }
            }

            return null;
        }

        // Prefer the original two-page structure. If all notes do not fit at a
        // readable scale, allow the second section to continue in the SAME PDF.
        var fittedScale = SelectScale(2);
        return fittedScale.HasValue
            ? Render(fittedScale.Value)
            : Render(.66f, flowNotes: true);
    }

    private static void ExecutiveInventoryNotes(ColumnDescriptor content, string[] notes, bool ar)
    {
        if (notes.Length == 0)
            return;

        void Note(IContainer cell, string note) =>
            cell.Background(InventoryPdfLayout.HighlightGreen)
                .Border(.7f).BorderColor(ExecutiveSectionBorder)
                .PaddingVertical(3).PaddingHorizontal(6)
                .Text(note).FontSize(15).Bold().FontColor(Colors.Black);

        // Never leave the heading on its own page. Each following note is
        // indivisible and the section can flow to the next page if needed.
        content.Item().ShowEntire().Column(first =>
        {
            first.Item().Background(InventoryPdfLayout.SectionColor)
                .Border(.7f).BorderColor(ExecutiveSectionBorder).Padding(4)
                .Text(ar ? "ملاحظات الجرد" : "Inventory notes")
                .FontSize(16).Bold().FontColor(Colors.Black);
            Note(first.Item(), notes[0]);
        });

        foreach (var note in notes.Skip(1))
            Note(content.Item().ShowEntire(), note);
    }

    private static string ExecutiveTitleRibbonSvg(int width){
        const int svgHeight=36;
        return $"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{svgHeight}' viewBox='0 0 {width} {svgHeight}'><path d='M 12 0 H {width-12} L {width} {svgHeight/2} L {width-12} {svgHeight} H 12 L 0 {svgHeight/2} Z' fill='#E4EBDD'/></svg>";
    }
    private static void ScopeField(IContainer container,string label,string value,string? color){
        container.PaddingHorizontal(3).Column(c=>{
            c.Item().Height(22).ScaleToFit().AlignCenter().Text(label).FontSize(12).Bold().FontColor(Colors.Black);
            c.Item().Height(29).ScaleToFit().AlignCenter().Text(t=>{var span=t.Span(value).FontSize(16).Bold().FontColor(Colors.Black);if(color!=null)span.BackgroundColor(color);});
        });
    }
    private static void Kpi(IContainer container,string label,string value,string? highlight,bool audit=false){
        container.Border(ExecutiveSectionBorderWidth).BorderColor(ExecutiveSectionBorder).Background(Colors.White).Padding(4).Column(c=>{
            c.Item().Height(audit?26:23).ScaleToFit().AlignCenter().Text(label).FontSize(audit?16:12).Bold().FontColor(Colors.Black);
            c.Item().Height(audit?29:23).ScaleToFit().ContentFromLeftToRight().AlignCenter().Text(t=>{var span=t.Span(value).FontSize(audit?26:20).Bold().FontColor(Colors.Black);if(highlight!=null)span.BackgroundColor(highlight);});
        });
    }
    private static string StatusDonut((decimal Count,string Color)[] slices){
        var sum=slices.Sum(x=>x.Count);var offset=0d;const double radius=40;var circumference=2*Math.PI*radius;
        string F(double n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
        var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'><circle cx='50' cy='50' r='40' fill='none' stroke='#E4EAE1' stroke-width='16'/>");
        if(sum>0)foreach(var slice in slices.Where(x=>x.Count>0)){
            var fraction=(double)(slice.Count/sum);
            svg.Append($"<circle cx='50' cy='50' r='40' fill='none' stroke='{slice.Color}' stroke-width='16' stroke-dasharray='{F(circumference*fraction)} {F(circumference)}' transform='rotate({F(offset*360-90)} 50 50)'/>");offset+=fraction;
        }
        return svg.Append("</svg>").ToString();
    }
}
