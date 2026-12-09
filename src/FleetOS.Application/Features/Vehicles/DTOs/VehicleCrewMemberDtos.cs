using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public sealed record CrewPayRateDto(Guid Id, DateOnly EffectiveFrom, VehicleCrewPayBasis PayBasis, decimal Amount);

public sealed record CrewMemberDto(Guid Id, string Name, VehicleCrewRole? DefaultRole, CrewPayRateDto? CurrentRate);

public sealed record CrewPayRateInput(DateOnly EffectiveFrom, VehicleCrewPayBasis PayBasis, decimal Amount);

public sealed record CrewMemberProfileInput([Required, MaxLength(VehicleCrewMember.NameMaxLength)] string Name, VehicleCrewRole DefaultRole);

public sealed record CreateCrewMemberInput(
    [Required, MaxLength(VehicleCrewMember.NameMaxLength)] string Name,
    VehicleCrewRole DefaultRole,
    [Required] CrewPayRateInput Rate);

public sealed class CrewMemberQuery : PagedRequest
{
    [MaxLength(VehicleCrewMember.NameMaxLength)]
    public string? Search { get; init; }
}
