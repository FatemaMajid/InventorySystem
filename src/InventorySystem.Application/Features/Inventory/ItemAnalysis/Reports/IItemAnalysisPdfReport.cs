using InventorySystem.Application.Features.Inventory.ItemAnalysis;

namespace InventorySystem.Application.Features.Inventory.ItemAnalysis.Reports;

// The document is generated from the server's authoritative inventory snapshot.
public sealed record ItemAnalysisPdfNote(int DetailId, string Text);
public sealed record ItemAnalysisPdfRequest(
    int Year, int Type, string Mode, bool Arabic,
    int[] DetailIds, int[]? BranchIds, int[]? StoreIds,
    string[]? MainCodes, string[]? SubCodes,
    string? Search, ItemAnalysisPdfNote[]? Notes, int[]? Issues, string? FilterSummary = null);

public interface IItemAnalysisPdfReport
{
    byte[] Generate(AnalysisSnapshot snapshot, ItemAnalysisPdfRequest request);
}
