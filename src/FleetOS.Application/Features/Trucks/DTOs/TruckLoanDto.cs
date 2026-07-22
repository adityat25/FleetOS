using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckLoanDto
{
    public Guid Id { get; set; }

    public Guid TruckId { get; set; }

    public string TruckNumber { get; set; }
        = string.Empty;

    public string LoanProvider { get; set; }
        = string.Empty;

    public decimal LoanAmount { get; set; }

    public decimal InterestRate { get; set; }

    public int TenureMonths { get; set; }

    public decimal EMIAmount { get; set; }

    public DateOnly LoanStartDate { get; set; }

    public DateOnly LoanEndDate { get; set; }

    public TruckLoanStatusEnum Status
    {
        get;
        set;
    }
}
