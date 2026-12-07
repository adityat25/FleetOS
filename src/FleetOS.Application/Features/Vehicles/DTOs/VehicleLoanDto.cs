using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleLoanDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public Guid VehicleId { get; set; }

    public string VehicleNumber { get; set; }
        = string.Empty;

    public string LoanProvider { get; set; }
        = string.Empty;

    public decimal LoanAmount { get; set; }

    public decimal InterestRate { get; set; }

    public int TenureMonths { get; set; }

    public decimal EMIAmount { get; set; }

    public DateOnly LoanStartDate { get; set; }

    public DateOnly LoanEndDate { get; set; }

    public VehicleLoanStatusEnum Status
    {
        get;
        set;
    }
}
