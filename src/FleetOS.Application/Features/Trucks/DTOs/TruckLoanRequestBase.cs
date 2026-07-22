using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckLoanRequestBase
{
    public Guid TruckId { get; set; }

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
    CreateTruckLoanRequest
    : TruckLoanRequestBase
{
}
public sealed class
    UpdateTruckLoanRequest
    : TruckLoanRequestBase
{
}
public sealed class
    ChangeTruckLoanStatusRequest
{
    public TruckLoanStatusEnum Status
    {
        get;
        set;
    }
}