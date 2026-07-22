namespace FleetOS.Application.Features.Trucks.DTOs;

public class DriverAssignmentDto
{
    public Guid Id { get; set; }

    public Guid DriverId { get; set; }

    public string DriverName { get; set; }
        = string.Empty;

    public Guid TruckId { get; set; }

    public string TruckNumber { get; set; }
        = string.Empty;

    public DateTime AssignedDate { get; set; }

    public DateTime? ReleasedDate { get; set; }

    public bool IsCurrent { get; set; }

    public string? Remarks { get; set; }
}