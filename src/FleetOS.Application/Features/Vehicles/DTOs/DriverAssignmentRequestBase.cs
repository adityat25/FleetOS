namespace FleetOS.Application.Features.Vehicles.DTOs;

public class DriverAssignmentRequestBase
{
    public Guid DriverId { get; set; }

    public Guid VehicleId { get; set; }

    public DateTime AssignedDate { get; set; }

    public string? Remarks { get; set; }
}

public class CreateDriverAssignmentRequest
    : DriverAssignmentRequestBase
{
}

public class UpdateDriverAssignmentRequest
    : DriverAssignmentRequestBase
{
    public DateTime? ReleasedDate { get; set; }

    public bool IsCurrent { get; set; }
}