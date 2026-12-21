using System.Text.Json;
using InventorySystem.Application.Features.InventorySessions.Queries.GetInventoryDashboard;
using InventorySystem.Application.Features.InventorySessions.Queries.GetConsolidatedDashboard;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService {
    public async Task<byte[]> ExportRecommendationsAsync(int sessionId,string language,CancellationToken ct){
        var ar=Ar(language);var d=await _sender.Send(new GetInventoryDashboardQuery(sessionId),ct);var names=await Names(sessionId,ar,ct);
        var analysis=d.Analysis??throw new InvalidOperationException("Missing inventory analysis");
        return RenderAnalysis(ar,d.Session.InventoryDate.Year,Label(d.Session.InventoryType,ar),names,ar?analysis.Ar:analysis.En);
    }
    private async Task<byte[]> ConsolidatedRecommendationsAsync(GetConsolidatedDashboardQuery query,JsonElement result,bool ar,CancellationToken ct){
        var names=await ScopeNames(query,ar,ct);return RecommendationsPdf(ar,query.Year,ScopeType(query,ar),names,result);
    }
    // The synthetic smoke test supplies legacy payloads; the API supplies the exact shared document.
    private static byte[] RecommendationsPdf(bool ar,int year,string type,(string Branch,string Store) names,JsonElement result,bool individual=false){
        var analysis=result.TryGetProperty("analysis",out var a)?a.Deserialize<AnalysisDocuments>(new JsonSerializerOptions(JsonSerializerDefaults.Web)):null;
        return RenderAnalysis(ar,year,type,names,analysis is null?InventoryAnalysisReport.Build(result,ar):ar?analysis.Ar:analysis.En);
    }
    private static byte[] RenderAnalysis(bool ar,int year,string type,(string Branch,string Store) names,AnalysisDocument model){
        string L(string a,string e)=>ar?a:e;
        const string green="#28543E", pale="#E8EFE4", line="#A7B2A5";
        void Heading(IContainer b,string title)=>b.Background(pale).PaddingVertical(2).PaddingHorizontal(5).Text(title).FontSize(12).Bold().FontColor(green);
        void Table(IContainer container, AnalysisSection section)
        {
            const float width = 551f; // A4 portrait, 22pt margins
            const float fontSize = 10f;
            var weights = Enumerable.Range(0, section.Headers.Length).Select(i => section.Key switch
            {
                "indicators" => i == 1 ? .53f : i >= 2 ? 2.2f : 1.15f,
                "warehouses" => i == 0 ? 1.2f : i == 1 ? 2.3f : 2f,
                "plan" => i == 1 ? 2.8f : i == 3 ? 1.5f : i == 0 ? .75f : 1.4f,
                "branches" => i == 0 ? 1.2f : i == 1 || i == 3 ? 1.3f : .85f,
                "examples" => i == 2 ? 2f : 1f,
                _ => 1f
            }).ToArray();
            var widths = PdfTableLayout.Allocate(width, weights, section.Headers, section.Rows, fontSize);

            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    foreach (var columnWidth in widths) columns.RelativeColumn(columnWidth);
                });
                table.Header(header =>
                {
                    for (var i = 0; i < section.Headers.Length; i++)
                    {
                        var cell = header.Cell().Background(pale).Border(.5f).BorderColor(line)
                            .PaddingVertical(2).PaddingHorizontal(3).AlignMiddle().AlignCenter();
                        PdfTableLayout.DrawHeader(cell, section.Headers[i], widths[i], fontSize);
                    }
                });

                for (var rowIndex = 0; rowIndex < section.Rows.Length; rowIndex++)
                {
                    var blocks = PdfTableLayout.ComposeRow(section.Rows[rowIndex], widths, fontSize);
                    var height = PdfTableLayout.RowHeight(blocks);
                    for (var i = 0; i < blocks.Length; i++)
                    {
                        var prose = (section.Key == "plan" && i > 0)
                            || (section.Key == "warehouses" && i >= 1)
                            || (section.Key == "indicators" && i >= 2);
                        var cell = table.Cell().Background(rowIndex % 2 == 0 ? Colors.White : "#F6F8F4")
                            .Border(.5f).BorderColor(line).PaddingVertical(2).PaddingHorizontal(3);
                        PdfTableLayout.Draw(cell, blocks[i], height, bold: !prose, center: !prose);
                    }
                }
            });
        }
        QuestPDF.Settings.License=LicenseType.Community;InventoryPdfLayout.EnsureFont();
        return Document.Create(root=>root.Page(page=>{
            page.Size(PageSizes.A4);page.Margin(22);if(ar)page.ContentFromRightToLeft();
            page.DefaultTextStyle(x=>x.FontFamily(InventoryPdfLayout.Font,"DejaVu Sans").FontSize(10).FontColor(Colors.Black));
            InventoryPdfLayout.Frame(page);
            page.Header().Column(h=>{
                h.Spacing(2);
                h.Item().AlignCenter().Width(245).Height(40).Image(Logo(true)).FitUnproportionally();
                h.Item().PaddingVertical(2).AlignCenter().Text(model.Title+" "+year).FontSize(16).Bold().FontColor(green);
                h.Item().Height(1).Background("#D48237");
            });
            page.Content().PaddingTop(5).Column(c=>{
                c.Spacing(4);
                void Field(IContainer cell,string label,string value)=>cell.Padding(2).AlignCenter().Column(col=>{
                    col.Item().AlignCenter().Text(label).FontSize(9).FontColor(green).Bold();
                    col.Item().AlignCenter().Text(string.IsNullOrWhiteSpace(value)?"—":value).FontSize(10).Bold();
                });
                string Date(string? d)=>DateTime.TryParseExact(d,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var dt)?dt.ToString("dd-MM-yyyy"):d??"—";
                var period=string.IsNullOrEmpty(model.PeriodStart)?"—":model.PeriodStart==model.PeriodEnd?Date(model.PeriodStart):"\u200E"+Date(model.PeriodStart)+"\u200E"+L(" إلى "," to ")+"\u200E"+Date(model.PeriodEnd)+"\u200E";
                c.Item().BorderBottom(.5f).BorderColor(line).Row(row=>{
                    Field(row.RelativeItem(1),L("نوع الجرد","Inventory type"),type);
                    Field(row.RelativeItem(1),L("الفرع","Branch"),names.Branch);
                    Field(row.RelativeItem(1),L("المستودع","Warehouse"),names.Store);
                    Field(row.RelativeItem(1.4f),L("فترة الجرد","Count period"),period);
                    Field(row.RelativeItem(.7f),L("الفروع / الجلسات","Branches / sessions"),"\u200E"+model.BranchCount+" / "+model.SessionCount+"\u200E");
                });
                if(model.Decisions.Length>0)c.Item().Border(.8f).BorderColor("#A75650").Background("#FBF4F2").Padding(4).Column(d=>{d.Spacing(1);d.Item().Text(L("المطلوب من الإدارة","Management decisions requested")).Bold().FontSize(11.5f);for(int i=0;i<model.Decisions.Length;i++)d.Item().Text($"{i+1}. {model.Decisions[i]}");});
                foreach(var section in model.Sections){
                    c.Item().EnsureSpace(section.Key=="targets"?225:55).Column(s=>{s.Spacing(2);Heading(s.Item(),section.Title);foreach(var p in section.Paragraphs)s.Item().Text((section.Key=="improvements"?"• ":"")+p).FontSize(10);if(section.Rows.Length>0)Table(s.Item(),section);});
                }
                c.Item().Text(L("التوصية النهائية: معالجة أسباب الفروقات قبل تسوية الأرصدة، وتوحيد الإجراءات وقياس التحسن بجرد لاحق.","Final recommendation: resolve variance causes before adjustments, standardize procedures, and verify improvement at a later count.")).FontSize(10).Bold();
                c.Item().Text(model.Note).FontSize(9);
                if(model.Decisions.Length>0)c.Item().EnsureSpace(85).ShowEntire().Table(t=>{t.ColumnsDefinition(col=>{for(int i=0;i<3;i++)col.RelativeColumn();});foreach(var label in new[]{L("إعداد","Prepared by"),L("تدقيق","Reviewed by"),L("اعتماد","Approved by")})t.Cell().Border(.5f).BorderColor(line).Column(col=>{col.Item().Background(pale).Padding(2).AlignCenter().Text(label).Bold();col.Item().Padding(3).Text(L("الاسم:\nالتوقيع:\nالتاريخ:","Name:\nSignature:\nDate:"));});});
            });
            page.Footer().BorderTop(.5f).BorderColor(line).PaddingTop(3).Row(row=>{
                row.RelativeItem().AlignCenter().Text(InventoryPdfLayout.FooterDate(DateTimeOffset.UtcNow,ar)).FontSize(9).Bold();
                row.RelativeItem().AlignCenter().DefaultTextStyle(x=>x.FontSize(9).Bold()).Text(t=>{t.CurrentPageNumber();t.Span(" / ");t.TotalPages();});
                row.RelativeItem().AlignCenter().Text(Division(ar)).FontSize(9).Bold();
            });
        })).GeneratePdf();
    }
}
