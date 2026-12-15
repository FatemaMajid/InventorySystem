using ClosedXML.Excel;

namespace InventorySystem.Infrastructure.Reports;

internal static class InventoryPrintExcel
{
    internal static void Apply(XLWorkbook workbook)
    {
        foreach (var sheet in workbook.Worksheets)
        {
            foreach (var cell in sheet.CellsUsed())
            {
                // Dark title/header cells retain their contrasting white labels.
                var font = cell.Style.Font;
                font.Bold = true;
                font.FontSize = Math.Max(14, font.FontSize);
                if (cell.DataType == XLDataType.Number || cell.DataType == XLDataType.DateTime || cell.DataType == XLDataType.TimeSpan)
                {
                    font.FontColor = XLColor.Black;
                    font.FontSize = Math.Max(15, font.FontSize);
                    var format = cell.Style.NumberFormat.Format;
                    if (!string.IsNullOrEmpty(format))
                        cell.Style.NumberFormat.Format = format.Replace("[Red]", "", StringComparison.OrdinalIgnoreCase);
                }
            }
            // Respect logo and merged-title layout. Only enlarge actual used data rows;
            // do not change column widths or chart anchors after native charts are positioned.
            var last = sheet.LastRowUsed();
            if (last == null) continue;
            for (var i = 9; i <= last.RowNumber(); i++)
            {
                var row = sheet.Row(i);
                if (row.Height >= 15) row.Height = Math.Max(row.Height, 28);
            }
        }
    }
}
