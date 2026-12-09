using System.ComponentModel.DataAnnotations;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public sealed record VehicleCrewAssignmentDto(
    Guid Id, string Name, VehicleCrewRole Role, DateOnly AssignedOn, DateOnly? ReleasedOn, bool CanRecordDuty = false);

public sealed record CrewDutyDto(Guid Id, string Name, DateOnly DutyOn, decimal Amount);

public sealed record RecordCrewDutyRequest([Required] DateOnly? DutyOn);

public sealed record VehicleCrewMemberOption(Guid Id, string Name, VehicleCrewRole? DefaultRole);

public sealed record VehicleCrewRosterDto(
    DateOnly Today,
    bool CanAssign,
    IReadOnlyList<VehicleCrewAssignmentDto> Assignments,
    IReadOnlyList<VehicleCrewMemberOption> AvailableMembers,
    IReadOnlyList<CrewDutyDto> RecentDuty);

public sealed record AssignVehicleCrewRequest(
    Guid? CrewMemberId,
    [MaxLength(VehicleCrewMember.NameMaxLength)] string? NewMemberName,
    VehicleCrewRole Role,
    [Required] DateOnly? AssignedOn);

public sealed record ReleaseVehicleCrewRequest([Required] DateOnly? ReleasedOn);
