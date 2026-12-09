using System.Security.Claims;
using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Route("api/invoice-adjustments")]
[Authorize(Policy = FleetPermissions.Billing)]
public sealed class InvoiceAdjustmentsController(IInvoiceAdjustmentService service) : BaseController
{
    private string Actor => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<ActionResult<PagedResult<InvoiceAdjustmentDto>>> List([FromQuery] InvoiceAdjustmentQuery query,
        CancellationToken ct) => query.PageNumber is > 0 and <= 1_000_000 && query.PageSize > 0
        ? await service.ListAsync(query, ct) : BadRequest(new { message = "Use a positive page number and page size." });

    [HttpPost]
    public async Task<IActionResult> RequestAdjustment(InvoiceAdjustmentInput input, CancellationToken ct) =>
        HandleResponse(await service.RequestAsync(input, Actor, ct));

    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, ReviewInvoiceAdjustment input, CancellationToken ct) =>
        HandleResponse(await service.ReviewAsync(id, input, Actor, ct));

    [HttpPost("{id:guid}/post")]
    public async Task<IActionResult> Post(Guid id, PostInvoiceAdjustment input, CancellationToken ct) =>
        HandleResponse(await service.PostAsync(id, input, Actor, ct));

    [HttpGet("trips/{id:guid}")]
    public async Task<ActionResult<TripBillingReconciliation>> Reconcile(Guid id, CancellationToken ct) =>
        await service.ReconcileAsync(id, ct) is { } row ? row : NotFound();
}
