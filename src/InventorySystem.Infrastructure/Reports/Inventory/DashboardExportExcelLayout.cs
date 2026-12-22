using System;
using System.Globalization;
using ClosedXML.Excel;

namespace InventorySystem.Infrastructure.Reports;

public sealed partial class DashboardExportService
{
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
}
