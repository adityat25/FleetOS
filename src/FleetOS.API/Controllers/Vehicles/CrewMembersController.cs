using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Vehicles;

[Route("api/crew-members")]
public sealed class CrewMembersController(IVehicleCrewDirectory directory, IAuthorizationService authorization) : BaseController
{
    private string Actor => User.Identity?.Name ?? "Staff";

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] CrewMemberQuery query, CancellationToken ct)
    {
        var costs = await authorization.AuthorizeAsync(User, FleetPermissions.OperationalCosts);
        return HandleResponse(Result<PagedResult<CrewMemberDto>>.Ok(
            await directory.ListAsync(query, costs.Succeeded, ct)));
    }

    [Authorize(Policy = FleetPermissions.OperationalCosts)]
    [HttpGet("{memberId:guid}/rates")]
    public async Task<ActionResult<IReadOnlyList<CrewPayRateDto>>> Rates(Guid memberId, CancellationToken ct)
    {
        var rates = await directory.GetRatesAsync(memberId, ct);
        return rates is null ? NotFound() : Ok(rates);
    }

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateCrewMemberInput input, CancellationToken ct) =>
        HandleResponse(await directory.CreateAsync(input, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPut("{memberId:guid}")]
    public async Task<IActionResult> Update(Guid memberId, CrewMemberProfileInput input, CancellationToken ct) =>
        HandleResponse(await directory.UpdateAsync(memberId, input, Actor, ct));

    [Authorize(Policy = FleetPermissions.OperationsWrite)]
    [HttpPost("{memberId:guid}/rates")]
    public async Task<IActionResult> AddRate(Guid memberId, CrewPayRateInput input, CancellationToken ct) =>
        HandleResponse(await directory.AddRateAsync(memberId, input, Actor, ct));
}
