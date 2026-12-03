using Microsoft.AspNetCore.Mvc;
using TitleFlow.Api.Application.Abstractions;
using TitleFlow.Api.Contracts.Titles;

namespace TitleFlow.Api.Controllers;

[ApiController]
[Route("api/titles")]
public sealed class TitlesController(ITitleService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<TitleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TitleResponse>>> Search([FromQuery] TitleFilter filter, CancellationToken ct) => Ok(await service.SearchAsync(filter, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TitleResponse>> Get(int id, CancellationToken ct) => await service.GetAsync(id, ct) is { } title ? Ok(title) : NotFound();

    [HttpPost]
    [ProducesResponseType<TitleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TitleResponse>> Create(CreateTitleRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<TitleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TitleResponse>> Update(int id, UpdateTitleRequest request, CancellationToken ct) => await service.UpdateAsync(id, request, ct) is { } title ? Ok(title) : NotFound();

    [HttpDelete]
    public async Task<IActionResult> Delete(DeleteTitlesRequest request, CancellationToken ct) => Ok(new { deletedCount = await service.DeleteAsync(request.Ids, ct) });

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteOne(int id, CancellationToken ct) => Ok(new { deletedCount = await service.DeleteAsync([id], ct) });

    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardResponse>> Dashboard(CancellationToken ct) => Ok(await service.GetDashboardAsync(ct));

    [HttpGet("dropdowns")]
    public async Task<ActionResult<DropdownData>> Dropdowns([FromQuery] string? query = null, [FromQuery] int limit = 10_000, CancellationToken ct = default) =>
        Ok(await service.GetDropdownsAsync(query, limit, ct));

    [HttpGet("multiple-invoices")]
    [ProducesResponseType<PagedResult<MultipleInvoiceTitleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MultipleInvoiceTitleResponse>>> MultipleInvoices(
        [FromQuery] TitleFilter filter, CancellationToken ct) =>
        Ok(await service.GetMultipleInvoiceTitlesAsync(filter, ct));

    [HttpPost("import/preview")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public async Task<ActionResult<ImportPreview>> Preview(IFormFile file, CancellationToken ct) => Ok(await service.PreviewImportAsync(file, ct));

    [HttpPost("import/commit")]
    public async Task<IActionResult> Commit(CommitImportRequest request, CancellationToken ct) => Ok(new { savedCount = await service.CommitImportAsync(request.ImportToken, ct) });

    [HttpPatch("multiple-invoices/review")]
    [ProducesResponseType<ReviewTitleInvoicesResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReviewTitleInvoicesResult>> ReviewPendingInvoices(
        ReviewTitleInvoicesRequest request, CancellationToken ct) =>
        Ok(await service.ReviewPendingInvoicesAsync(request, ct));

    [HttpGet("template")]
    public async Task<IActionResult> Template(CancellationToken ct) => File(await service.CreateTemplateAsync(ct), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "UploadTitles.xlsx");

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] TitleFilter filter, CancellationToken ct) => File(await service.ExportAsync(filter, ct), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"TitleRecords-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
}
