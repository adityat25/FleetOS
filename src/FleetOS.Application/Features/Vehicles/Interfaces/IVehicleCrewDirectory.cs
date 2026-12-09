using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Vehicles.Interfaces;

public interface IVehicleCrewDirectory
{
    Task<PagedResult<CrewMemberDto>> ListAsync(CrewMemberQuery query, bool includeCosts, CancellationToken ct);
    Task<IReadOnlyList<CrewPayRateDto>?> GetRatesAsync(Guid memberId, CancellationToken ct);
    Task<Result<Guid>> CreateAsync(CreateCrewMemberInput input, string actor, CancellationToken ct);
    Task<Result> UpdateAsync(Guid memberId, CrewMemberProfileInput input, string actor, CancellationToken ct);
    Task<Result> AddRateAsync(Guid memberId, CrewPayRateInput input, string actor, CancellationToken ct);
}
