using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class EMIInstallmentDto
{
    public Guid Id { get; set; }

    public Guid TruckLoanId { get; set; }

    public int InstallmentNumber
    {
        get;
        set;
    }

    public DateOnly DueDate
    {
        get;
        set;
    }

    public DateOnly? PaidDate
    {
        get;
        set;
    }

    public decimal EMIAmount
    {
        get;
        set;
    }

    public decimal PaidAmount
    {
        get;
        set;
    }

    public decimal PenaltyAmount
    {
        get;
        set;
    }

    public string? PaymentReferenceNo
    {
        get;
        set;
    }

    public EMIStatusEnum Status
    {
        get;
        set;
    }
}
