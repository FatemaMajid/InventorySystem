using InventorySystem.Application.Features.Inventory.ItemAnalysis.Catalog;
using InventorySystem.Application.Features.Inventory.ItemAnalysis.Reviews;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using InventorySystem.API.Authorization;
using InventorySystem.Application.Common.Authorization;
using InventorySystem.Application.Features.Inventory.ItemAnalysis;
using InventorySystem.Application.Features.Inventory.ItemAnalysis.Reports;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystem.API.Controllers;

[ApiController]
[Route("api/ItemAnalysis")]
[HasPermission(PermissionCodes.ComparisonView)]
public sealed class ItemAnalysisController(IMediator mediator, IItemAnalysisPdfReport pdfReport) : ControllerBase
{
    [HttpGet("catalog/options")]
    public async Task<IActionResult> CatalogOptions([FromServices] ICatalogContext catalog, CancellationToken ct)
    {
        var index = await CatalogIndex.Load(catalog, ct);
        return Ok(index.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Get(int year, int type, CancellationToken cancellationToken)
    {
        if (year is < 1900 or > 9998 || type is < 0 or > 2)
            return BadRequest();

        return Ok(await mediator.Send(new ItemAnalysisQuery(year, type), cancellationToken));
    }

    [HttpPost("export/pdf")]
    [HasPermission(PermissionCodes.ComparisonExport)]
    public async Task<IActionResult> ExportPdf([FromBody] ItemAnalysisPdfRequest request, CancellationToken ct)
    {
        if (request.Year is < 1900 or > 9998 || request.Type is < 0 or > 2 ||
            request.DetailIds is null || request.DetailIds.Length > 60000 ||
            request.Mode is not ("details" or "sections" or "branches" or "executive"))
            return BadRequest();
        var snapshot = await mediator.Send(new ItemAnalysisQuery(request.Year, request.Type), ct);
        var pdf = pdfReport.Generate(snapshot, request);
        return File(pdf, "application/pdf", $"ItemAnalysis_{request.Year}_{DateTime.UtcNow:yyyyMMdd}.pdf");
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("catalog")]
    public Task<IActionResult> Save(SaveCatalog request, CancellationToken ct)
        => Write(request, ct);

    [Authorize(Roles = "Manager")]
    [HttpPost("reviews")]
    public Task<IActionResult> Accept(AcceptReview request, CancellationToken ct)
        => Write(request, ct);

    private async Task<IActionResult> Write(IRequest<bool> command, CancellationToken ct)
    {
        try
        {
            if (!await mediator.Send(command, ct)) return BadRequest();
            return Ok(new { saved = true });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql &&
                  (sql.Number == 2601 || sql.Number == 2627))
        {
            return Conflict();
        }
    }
}
