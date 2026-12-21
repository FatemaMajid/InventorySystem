using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

internal static class FilteredComparisonPdf
{
    internal static string SummaryTitle(bool ar) =>
        ar ? "التقرير الإداري المختصر حسب الفلترة" : "Filtered executive summary";

    internal static void Totals(
        ColumnDescriptor content,
        bool ar,
        IReadOnlyList<(string Label, string Value)> metrics,
        string? title = null)
    {
        content.Item().PaddingTop(12).ShowEntire().Column(summary =>
        {
            summary.Item()
                .Background(InventoryPdfLayout.SectionColor)
                .Padding(7)
                .AlignCenter()
                .Text(title ?? (ar
                    ? "إجماليات النتائج المفلترة (القيم والأسعار بالدينار العراقي)"
                    : "Filtered totals (prices and values in IQD)"))
                .Bold().FontSize(14);

            summary.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    for (var i = 0; i < 4; i++)
                        columns.RelativeColumn();
                });

                foreach (var metric in metrics)
                {
                    table.Cell()
                        .Border(0.5f)
                        .BorderColor(InventoryPdfLayout.BorderColor)
                        .PaddingVertical(6)
                        .PaddingHorizontal(5)
                        .Column(cell =>
                        {
                            const float width = PdfTableLayout.A3ContentWidth / 4f - 12f;
                            PdfTableLayout.DrawText(cell.Item(), metric.Label, width, 13.5f);
                            PdfTableLayout.DrawText(cell.Item().PaddingTop(3), metric.Value, width, 16f,
                                InventoryPdfLayout.HighlightFor(metric.Label));
                        });
                }
            });
        });
    }

    internal static void ScopeNotice(ColumnDescriptor content, bool ar, int count)
    {
        if (count == 0)
            return;

        content.Item().PaddingTop(8).Text(ar
            ? "توجد ملاحظات على اكتمال بيانات الجرد؛ التفاصيل بعد جدول الأصناف."
            : "Inventory data completeness notes are listed after the item table.")
            .FontSize(13).Bold().FontColor(Colors.Black);
    }
}
