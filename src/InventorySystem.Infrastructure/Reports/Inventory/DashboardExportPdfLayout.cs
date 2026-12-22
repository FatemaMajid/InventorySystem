using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService
{
    private static void PdfSection(ColumnDescriptor c,string title,bool ar,bool compact=false)
    {
        PdfSectionCell(c.Item()).Text(title).Bold().FontSize(compact?13:16).FontColor(Colors.Black);
    }

    private static void PdfBlock(ColumnDescriptor c,string title,bool ar,Action<ColumnDescriptor> content)
    {
        c.Item().ShowEntire().Column(block => {
            PdfSection(block,title,ar);
            content(block);
        });
    }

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

    private static void PdfHeader(TableDescriptor table,string text) => table.Cell().Background("#" + Pale)
        .Padding(6).AlignCenter().Text(text).Bold().FontColor(Colors.Black).FontSize(14);
}