using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Billings;

[Authorize(Policy = FleetPermissions.Billing)]
public sealed class ReceivablesController(IReceivablesService service) : BaseController
{
    [HttpGet("summary")]
    public Task<ReceivablesTotals> Summary(CancellationToken ct) => service.SummaryAsync(ct);

    [HttpGet("customers")]
    public async Task<ActionResult<PagedResult<ReceivableCustomer>>> Customers([FromQuery] ReceivablesQuery query,
        CancellationToken ct) => ValidPage(query) ? await service.CustomersAsync(query, ct) :
        BadRequest(new { message = "Use a positive page number and page size." });

    [HttpGet("customers/{id:guid}/invoices")]
    public async Task<ActionResult<PagedResult<ReceivableInvoice>>> Invoices(Guid id, [FromQuery] PagedRequest query,
        CancellationToken ct) => ValidPage(query) ? await service.InvoicesAsync(id, query, ct) :
        BadRequest(new { message = "Use a positive page number and page size." });

    private static bool ValidPage(PagedRequest query) => query.PageNumber is > 0 and <= 1_000_000 && query.PageSize > 0;
}
