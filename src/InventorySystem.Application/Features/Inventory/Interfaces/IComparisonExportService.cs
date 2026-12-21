namespace InventorySystem.Application.Common.Interfaces;

public interface IComparisonExportService
{
    Task<string> GetFileNameAsync(int id,string extension,string language,string? status,string? search,int? unitId,bool withoutUnit,int? categoryId,CancellationToken ct, string? merchandiseType = null, bool summaryOnly = false, bool reviewOnly = false, string? catalogSelection = null);
    Task<byte[]> ExportExcelAsync(
        int sessionId,
        string? itemCode,
        string? itemName,
        int? categoryId,
        int? unitId,
        string? status,
        string sortBy,
        bool descending,
        string language,
        CancellationToken cancellationToken, bool withoutUnit = false, string? merchandiseType = null, bool reviewOnly = false, string? catalogSelection = null);

    Task<byte[]> ExportPdfAsync(
        int sessionId,
        string? itemCode,
        string? itemName,
        int? categoryId,
        int? unitId,
        string? status,
        string sortBy,
        bool descending,
        string language,
        CancellationToken cancellationToken, bool withoutUnit = false, string? merchandiseType = null, bool summaryOnly = false, bool reviewOnly = false, string? catalogSelection = null);
}
