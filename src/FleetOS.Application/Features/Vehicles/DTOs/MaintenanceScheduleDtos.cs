using System.ComponentModel.DataAnnotations;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public sealed record VehicleTypeLookup(int Id, string Code, string Name, bool IsActive);
public sealed record MaintenanceInterval(ServiceTypeEnum ServiceType, int? IntervalKm, int? IntervalMonths);
public sealed record MaintenanceOverrideInput(ServiceTypeEnum ServiceType, int? IntervalKm, int? IntervalMonths, string? Reason);

public sealed record MaintenanceTemplateDto(Guid Id, int VehicleTypeId, string Manufacturer, string Model,
    string? EngineVariant, int? ModelYearFrom, int? ModelYearTo, string? OperatingProfile, string? SourceReference,
    int Version, Guid Revision, DateTime? PublishedAt, bool IsActive, IReadOnlyList<MaintenanceInterval> Items);

public sealed class MaintenanceTemplateInput
{
    public int VehicleTypeId { get; init; }
    [Required, MaxLength(100)] public string Manufacturer { get; init; } = "";
    [Required, MaxLength(100)] public string Model { get; init; } = "";
    [MaxLength(100)] public string? EngineVariant { get; init; }
    [Range(1900, 9999)] public int? ModelYearFrom { get; init; }
    [Range(1900, 9999)] public int? ModelYearTo { get; init; }
    [MaxLength(100)] public string? OperatingProfile { get; init; }
    [MaxLength(500)] public string? SourceReference { get; init; }
    public Guid? Revision { get; init; }
    [MaxLength(20)] public IReadOnlyList<MaintenanceInterval> Items { get; init; } = [];
}

public sealed record MaintenanceRevisionInput(Guid Revision);
public sealed record MaintenanceAssignmentInput(Guid Revision, Guid? TemplateId);
public sealed record MaintenanceOverrideUpdate(Guid Revision, int? IntervalKm, int? IntervalMonths,
    [StringLength(500)] string? Reason);
public sealed record MaintenanceConfigurationDto(Guid VehicleId, Guid Revision, string? EngineVariant,
    string? OperatingProfile, MaintenanceTemplateDto? Template, IReadOnlyList<MaintenanceTemplateDto> Matches,
    IReadOnlyList<MaintenanceOverrideInput> Overrides);

public sealed record ServicePredictionDto(Guid VehicleId, string VehicleNumber, string? RegistrationNumber,
    ServiceTypeEnum ServiceType, long? TargetOdometerKm, DateOnly? ScheduledDate, DateOnly? ProjectedMileageDate,
    long? RemainingKm, string Status, string? OdometerSource, string? DateSource, string Reason,
    Guid? ServiceHistoryId, Guid? TemplateId, Guid? OverrideId, DateTime CalculatedAt);

public sealed record VehicleMaintenanceStatusDto(Guid VehicleId, string VehicleNumber, string? RegistrationNumber,
    string Status, IReadOnlyList<ServicePredictionDto> Services);
