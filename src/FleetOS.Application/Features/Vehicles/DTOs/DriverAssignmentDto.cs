namespace FleetOS.Application.Features.Vehicles.DTOs;

public class DriverAssignmentDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public Guid DriverId { get; set; }

    public string DriverName { get; set; }
        = string.Empty;

    public Guid VehicleId { get; set; }

    public string VehicleNumber { get; set; }
        = string.Empty;

    public DateTime AssignedDate { get; set; }

    public DateTime? ReleasedDate { get; set; }

    public bool IsCurrent { get; set; }

    public string? Remarks { get; set; }
}