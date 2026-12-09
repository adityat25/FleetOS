using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Analytics;

public sealed class VehicleServicePrediction
{
    public Guid VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public ServiceTypeEnum ServiceType { get; set; }
    public long? TargetOdometerKm { get; set; }
    public DateOnly? ScheduledDate { get; set; }
    public DateOnly? ProjectedMileageDate { get; set; }
    public long? RemainingKm { get; set; }
    public string? OdometerSource { get; set; }
    public string? DateSource { get; set; }
    public Guid? ServiceHistoryId { get; set; }
    public Guid? TemplateId { get; set; }
    public Guid? OverrideId { get; set; }
    public bool IsIncomplete { get; set; }
    public string Reason { get; set; } = "";
    public Guid InputVersion { get; set; }
    public DateTime CalculatedAt { get; set; }
}
