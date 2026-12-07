using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Billings.DTOs;

public class PaymentDto
{
    public Guid Id
    {
        get;
        set;
    }
    public bool IsActive { get; set; }

    public Guid CustomerId
    {
        get;
        set;
    }

    public string CustomerName
    {
        get;
        set;
    } = null!;

    public string PaymentNumber
    {
        get;
        set;
    } = null!;

    public DateTime PaymentDate
    {
        get;
        set;
    }

    public decimal TotalAmount
    {
        get;
        set;
    }

    public decimal AllocatedAmount
    {
        get;
        set;
    }

    public decimal UnallocatedAmount
    {
        get;
        set;
    }

    public PaymentModeEnum PaymentMode
    {
        get;
        set;
    }

    public string? ReferenceNumber
    {
        get;
        set;
    }

    public string? Remarks
    {
        get;
        set;
    }
}