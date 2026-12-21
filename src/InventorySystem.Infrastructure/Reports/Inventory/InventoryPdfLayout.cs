using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Drawing;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

internal static class InventoryPdfLayout {
    internal const string Font = "Cairo";
    // QuestPDF may not discover fonts installed outside the application directory.
    private static readonly Lazy<bool> RegisteredCairo = new(() => {
        var directory = "/usr/local/share/fonts/cairo";
        var paths = new[]{Path.Combine(directory,"Cairo-Regular.ttf"),Path.Combine(directory,"Cairo-Bold.ttf")};
        var candidates = paths.All(File.Exists) ? paths : new[]{Path.Combine(directory,"Cairo.ttf")};
        foreach(var path in candidates.Where(File.Exists)){
            using var stream = File.OpenRead(path);
            FontManager.RegisterFont(stream);
        }
        return candidates.All(File.Exists);
    });
    internal static void EnsureFont() { _ = RegisteredCairo.Value; }

    internal const string SectionColor = "#EAF1E5";
    internal const string BorderColor = "#000000";
    internal const float LogoWidth = 385f;
    internal const float LogoHeight = 79f;
    internal const string FrameColor = "#536B55";
    internal const string PageFrameColor = "#000000";
    internal const float PageFrameThickness = 1.25f;
    internal const string AlternateRowColor = "#F6F9F4";
    internal const string TotalRowColor = "#EAF1E5";
    internal const string HighlightYellow = "#FFE89B";
    internal const string HighlightOrange = "#FFCBA6";
    internal const string HighlightGreen = "#BCE9CD";

    // Shared print highlighting; preserve the original semantic palette.
    internal static string? HighlightFor(string label) => label switch {
        "الفرع" or "Branch" or "نوع الجرد" or "Inventory Type" or "Inventory type" or
        "نوع المقارنة" or "Comparison type" or "نوع النتائج" or "Result category" => HighlightYellow,
        "المستودع" or "المخزن" or "Store" or "Warehouse" => HighlightOrange,
        "فرق القيمة" or "الفرق بالقيمة" or "صافي الفرق" or "صافي الفرق المالي" or "فرق القيمة المالية" or
        "Value Difference" or "Value difference" or "Net difference" or "Net value variance" or "الفرق" or "Difference" or
        "نسبة الفرق" or "Difference Percentage" or "Difference percentage" => HighlightOrange,
        "فرق الكمية" or "Quantity Difference" or "Quantity difference" => HighlightYellow,
        "ملاحظة" or "Note" or "ملاحظات الجرد" or "Inventory notes" => HighlightGreen,
        _ => null
    };

    internal static void MetricText(IContainer container,string text,string label,float size,bool bold=true) {
        container.Text(t=>{
            var span=t.Span(text).FontSize(size+2).FontColor(Colors.Black);
            span.Bold();
            var color=HighlightFor(label);
            if(color!=null && !string.IsNullOrWhiteSpace(text)) span.BackgroundColor(color);
        });
    }

    internal static string SignedNumber(decimal value) => value>0?"+"+Number(value):Number(value);

    internal static string Number(decimal value) => value.ToString("#,##0.##", CultureInfo.GetCultureInfo("en-US"));

    internal static IContainer TableHeader(IContainer cell) => cell
        .Background(SectionColor).Border(0.75f).BorderColor(BorderColor)
        .PaddingVertical(8).PaddingHorizontal(3).AlignCenter().AlignMiddle();

    internal static IContainer TableBody(IContainer cell, bool alternate, bool total = false, float vertical = 7f) => cell
        .Background(total ? TotalRowColor : alternate ? AlternateRowColor : Colors.White)
        .Border(0.75f).BorderColor(BorderColor)
        .PaddingVertical(vertical).PaddingHorizontal(2.5f).AlignCenter().AlignMiddle();

    // The background slot spans the whole page, independently of content margins.
    internal static void Frame(PageDescriptor page) {
        page.Background().Padding(10).Border(PageFrameThickness).BorderColor(PageFrameColor).Background(Colors.White);
    }

    internal static string BranchHeading(string branch, bool ar) {
        // Keep the official branch name, including its prefix, as stored in the database.
        return branch.Trim();
    }

    internal static string FooterDate(DateTimeOffset issuedAt, bool ar) {
        var local = issuedAt.ToOffset(TimeSpan.FromHours(3));
        var day = CultureInfo.GetCultureInfo(ar ? "ar-IQ" : "en-US").DateTimeFormat.GetDayName(local.DayOfWeek);
        var date = local.ToString("dd-MM-yyyy",CultureInfo.InvariantCulture);
        return (ar ? "تاريخ التقرير: " : "Report date: ") + day + " " + (ar ? "\u200E" + date + "\u200E" : date);
    }

    internal static void Header(ColumnDescriptor column, byte[] logo, string title, string branch, bool highlight = true) {
        column.Item().PaddingBottom(12).AlignCenter().Width(LogoWidth).Height(LogoHeight).Image(logo).FitUnproportionally();
        column.Item().BorderTop(0.75f).BorderColor(FrameColor).Background(SectionColor).PaddingVertical(6).PaddingHorizontal(8)
            .AlignCenter().Text(title).FontColor(Colors.Black).Bold().FontSize(24);
        column.Item().PaddingTop(5).PaddingBottom(10)
            .AlignCenter().Text(t => { var span = t.Span(branch).FontColor(Colors.Black).FontSize(24).Bold(); if(highlight) span.BackgroundColor(HighlightYellow); });
    }

    internal static void InventoryInfo(ColumnDescriptor column, string title, params (string Label, string Value)[] fields) => InventoryInfo(column,title,true,fields);

    internal static void InventoryInfo(ColumnDescriptor column, string title, bool highlight, params (string Label, string Value)[] fields) {
        column.Item().ShowEntire().Column(block => {
            block.Item().PaddingTop(8).PaddingBottom(4).Background(SectionColor)
                .PaddingVertical(6).PaddingHorizontal(8).Text(title).FontSize(18).Bold().FontColor(Colors.Black);
            block.Item().Table(table => {
                table.ColumnsDefinition(cols => { cols.RelativeColumn(); cols.RelativeColumn(); });
                for (var i = 0; i < fields.Length; i++) {
                    var field = fields[i];
                    var span = i == fields.Length - 1 && fields.Length % 2 == 1 ? 2 : 1;
                    var width = PdfTableLayout.A3ContentWidth * span / 2f - 18f;
                    table.Cell().ColumnSpan((uint)span)
                        .Border(0.75f).BorderColor(BorderColor).PaddingVertical(6).PaddingHorizontal(8).Column(cell => {
                            PdfTableLayout.DrawText(cell.Item(), field.Label, width, 15f);
                            PdfTableLayout.DrawText(cell.Item().PaddingTop(3), field.Value, width, 18f,
                                highlight ? HighlightFor(field.Label) : null);
                        });
                }
            });
        });
    }

    internal static void Footer(IContainer container, string generated, string page, string of, string division) {
        container.BorderTop(0.75f).BorderColor("#D5E2CF").PaddingTop(7).Row(row => {
            row.RelativeItem().AlignCenter().Text(generated).FontSize(18).FontColor(Colors.Black).Bold();
            row.RelativeItem().AlignCenter().DefaultTextStyle(x => x.FontSize(14).FontColor(Colors.Black).Bold()).Text(text => {
                text.Span(page + " "); text.CurrentPageNumber(); text.Span(" " + of + " "); text.TotalPages();
            });
            row.RelativeItem().AlignCenter().Text(division).FontSize(18).FontColor(Colors.Black).Bold();
        });
    }
}
