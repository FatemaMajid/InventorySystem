using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace InventorySystem.Infrastructure.Reports;

/// <summary>
/// Shared print layout for inventory tables. Widths are physical points;
/// unbroken words, identifiers and numeric values are fitted before rendering.
/// </summary>
internal static class PdfTableLayout
{
    // A3 landscape minus the widest margins used by inventory reports.
    internal const float A3ContentWidth = 1130f;

    private static readonly Regex AtomicValue = new(
        @"^[+\-−]?[\d,.]+%?$|^\d{2,4}[-/]\d{1,2}[-/]\d{2,4}$",
        RegexOptions.CultureInvariant);

    internal sealed record TextBlock(string[] Lines, float FontSize, float LineHeight)
    {
        internal float Height => Lines.Length * LineHeight;
    }

    // Conservative estimates allow for bold Cairo and its fallback font.
    // The final rendering also fits each individual line to its cell.
    private static float Units(string? value)
    {
        var width = 0f;

        foreach (var character in value ?? "")
        {
            if (char.IsWhiteSpace(character))
                width += 0.38f;
            else if (char.IsDigit(character))
                width += 0.68f;
            else if (character is ',' or '.' or ':' or '-' or '+' or '/' or '%')
                width += 0.65f;
            else if (character is >= 'a' and <= 'z')
                width += character is 'm' or 'w' ? 0.95f : 0.72f;
            else if (character is >= 'A' and <= 'Z')
                width += 0.9f;
            else if (character is >= '\u0600' and <= '\u06FF' &&
                char.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
                width += 0.78f;
            else if (char.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark
                && character is not ('\u200E' or '\u200F'))
                width += 0.95f;
        }

        return width;
    }

    private static string[] Words(string? value) =>
        Regex.Split((value ?? "").Trim(), @"\s+").Where(word => word.Length > 0).ToArray();

    internal static bool IsAtomic(string? value) =>
        AtomicValue.IsMatch((value ?? "").Trim().Trim('\u200E', '\u200F'));

    private static bool IsStatusColumn(string header) =>
        string.Equals(header, "Status", StringComparison.OrdinalIgnoreCase) || header == "الحالة";

    private static float BodyFontSize(string header, float fontSize) =>
        fontSize;

    /// <summary>
    /// Retain the report's column priorities, but also give long numbers and
    /// header words more space. A single exceptional word cannot dominate a table.
    /// </summary>
    internal static float[] Allocate(
        float tableWidth,
        IReadOnlyList<float> weights,
        IReadOnlyList<string> headers,
        IReadOnlyList<string[]> rows,
        float fontSize)
    {
        if (weights.Count != headers.Count || weights.Count == 0)
            throw new ArgumentException("Table columns do not match the report headers.");

        var adjustedWeights = weights.Select((weight, i) =>
            IsStatusColumn(headers[i]) ? weight * 1.35f : weight).ToArray();
        var totalWeight = adjustedWeights.Sum();
        var preferred = new float[weights.Count];

        for (var i = 0; i < weights.Count; i++)
        {
            var original = tableWidth * adjustedWeights[i] / totalWeight;
            var status = IsStatusColumn(headers[i]);
            var longestHeading = Words(headers[i]).Select(Units).DefaultIfEmpty(0).Max();
            var content = rows.Select(row => row[i])
                .Select(value => IsAtomic(value)
                    ? Units(value)
                    : status
                        ? Math.Max(Units(value) / 2.8f, Words(value).Select(Units).DefaultIfEmpty(0).Max())
                        : Words(value).Select(Units).DefaultIfEmpty(0).Max() * 0.8f)
                .DefaultIfEmpty(0).Max();

            var measured = Math.Max(longestHeading * fontSize, content * BodyFontSize(headers[i], fontSize)) + 8f;
            preferred[i] = Math.Max(original * (status ? 1f : 0.85f), Math.Min(measured, original * 2f));
        }

        var sum = preferred.Sum();
        return preferred.Select(width => tableWidth * width / sum).ToArray();
    }

    internal static TextBlock Compose(string? value, float width, float fontSize, bool atomic = false)
    {
        var text = value ?? "";
        var paragraphs = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var maxWord = paragraphs
            .SelectMany(line => atomic ? new[] { line } : Words(line))
            .Select(Units)
            .DefaultIfEmpty(0)
            .Max();

        var available = Math.Max(1f, width - 2f);
        var size = atomic ? Math.Min(fontSize, available / Math.Max(0.1f, maxWord)) : fontSize;
        var lines = new List<string>();

        foreach (var paragraph in paragraphs)
        {
            if (atomic)
            {
                lines.Add(paragraph);
                continue;
            }

            var current = "";
            foreach (var word in Words(paragraph))
            {
                var candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length != 0 && Units(candidate) * size > available)
                {
                    lines.Add(current);
                    current = word;
                }
                else
                {
                    current = candidate;
                }
            }

            lines.Add(current);
        }

        // Cairo needs additional room above and below its baseline.
        return new TextBlock(lines.ToArray(), size, Math.Max(12f, size * 1.48f));
    }

    internal static TextBlock[] ComposeRow(
        string[] values, float[] widths, float fontSize,
        float horizontalPadding = 3f, IReadOnlyList<string>? headers = null)
    {
        return values.Select((value, index) =>
        {
            var size = headers is null ? fontSize : BodyFontSize(headers[index], fontSize);
            return Compose(value, widths[index] - 2 * horizontalPadding - 2f, size, IsAtomic(value));
        }).ToArray();
    }

    internal static float RowHeight(IEnumerable<TextBlock> cells, float minimum = 0)
        => Math.Min(300f, Math.Max(minimum, cells.Max(cell => cell.Height)));

    /// <summary>
    /// Every body cell in a table row receives the same content height and is
    /// indivisible. The whole row therefore waits for the next page if necessary.
    /// </summary>
    internal static void Draw(
        IContainer cell,
        TextBlock block,
        float height,
        bool bold = true,
        string? highlight = null,
        bool center = true)
    {
        var lineCount = Math.Max(1, block.Lines.Length);

        var lineHeight = Math.Min(
            block.LineHeight,
            height / lineCount
        );

        var fontSize = block.FontSize * Math.Min(
            1f,
            lineHeight / block.LineHeight
        );

        cell.ShowEntire().Height(height).AlignMiddle().Column(column =>
        {
            foreach (var line in block.Lines)
            {
                var lineContainer = column.Item().Height(lineHeight);
                if (IsAtomic(line))
                    lineContainer = lineContainer.ContentFromLeftToRight();
                if (center)
                    lineContainer = lineContainer.AlignCenter();

                lineContainer.AlignMiddle().ScaleToFit().Text(text =>
                {
                    var span = text.Span(line).FontSize(fontSize).FontColor(Colors.Black);
                    if (bold)
                        span.Bold();
                    if (highlight != null)
                        span.BackgroundColor(highlight);
                });
            }
        });
    }

    internal static void DrawText(IContainer cell, string text, float width, float fontSize,
        string? highlight = null)
    {
        var block = Compose(text, width, fontSize, IsAtomic(text));
        Draw(cell, block, block.Height, highlight: highlight);
    }

    internal static void DrawHeader(IContainer cell, string label, float width, float fontSize)
    {
        var block = Compose(label, width - 8f, fontSize);
        Draw(cell, block, block.Height);
    }

    internal static void DrawFixed(
        IContainer cell, string text, float width, float height,
        float fontSize, bool numeric = false, string? highlight = null)
    {
        var block = Compose(text, width, fontSize, numeric || IsAtomic(text));
        Draw(cell, block, height, highlight: highlight);
    }
}
