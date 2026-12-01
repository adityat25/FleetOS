using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleLoanRequestBase
{
    public Guid VehicleId { get; set; }

    public string LoanProvider { get; set; }
        = string.Empty;

    public decimal LoanAmount { get; set; }

    public decimal InterestRate { get; set; }

    public int TenureMonths { get; set; }

    public decimal EMIAmount { get; set; }

    public DateOnly LoanStartDate { get; set; }

    public DateOnly LoanEndDate { get; set; }
}
public sealed class
    CreateVehicleLoanRequest
    : VehicleLoanRequestBase
{
}
public sealed class
    UpdateVehicleLoanRequest
    : VehicleLoanRequestBase
{
}
public sealed class
    ChangeVehicleLoanStatusRequest
{
    public VehicleLoanStatusEnum Status
    {
        get;
        set;
    }
}