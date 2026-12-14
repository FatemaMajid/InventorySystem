using ClosedXML.Excel;

namespace InventorySystem.Application.Common.Excel;

public static class ExcelHeaderDetector
{
    private static readonly string[] RequiredColumns =
    {
        "ItemCode",
        "ItemName1",
        "Quantity",
        "Price"
    };

    public static (int HeaderRow, Dictionary<string, int> Columns)
        Detect(IXLWorksheet worksheet)
    {
        var best = new Dictionary<string, int>();
        var usedRange = worksheet.RangeUsed();

        if (usedRange == null)
            throw new ExcelHeaderException(InventorySystem.Application.Common.Localization.LocalizationKeys.Excel.EmptyFile, Array.Empty<string>());

        foreach (var row in usedRange.Rows())
        {
            var columns = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var cell in row.Cells())
            {
                var columnName = ExcelColumnMapper.Map(cell.GetString());

                if (columnName != null &&
                    !columns.ContainsKey(columnName))
                {
                    columns[columnName] = cell.Address.ColumnNumber;
                }
            }

            if (RequiredColumns.Count(columns.ContainsKey) > RequiredColumns.Count(best.ContainsKey)) best = columns;
            var hasRequiredColumns = RequiredColumns.All(
                required => columns.ContainsKey(required));

            if (hasRequiredColumns)
            {
                return (
                    row.RowNumber(),
                    columns
                );
            }
        }

        throw new ExcelHeaderException(InventorySystem.Application.Common.Localization.LocalizationKeys.Excel.InvalidHeaders, RequiredColumns.Where(c => !best.ContainsKey(c)).ToArray());
    }
}

public sealed class ExcelHeaderException : Exception {
    public string[] Missing { get; }
    public string? FileRole { get; set; }
    public ExcelHeaderException(string key, string[] missing) : base(key){
        Missing = missing;
    }
}
