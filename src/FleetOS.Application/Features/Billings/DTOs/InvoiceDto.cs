using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Billings.DTOs;

public class InvoiceDto
{
    public Guid Id
    {
        get;
        set;
    }
    public bool IsActive { get; set; }
    public DateTime? IssuedAt { get; set; }
    public decimal PostedAdjustmentTotal { get; set; }
    public decimal CreditBalance { get; set; }

    public Guid TripId
    {
        get;
        set;
    }

    public string TripNumber
    {
        get;
        set;
    } = null!;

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

    public string InvoiceNumber
    {
        get;
        set;
    } = null!;

    public DateOnly InvoiceDate
    {
        get;
        set;
    }

    public DateOnly DueDate
    {
        get;
        set;
    }

    public decimal FreightAmount
    {
        get;
        set;
    }

    public decimal GSTAmount
    {
        get;
        set;
    }

    public decimal TotalAmount
    {
        get;
        set;
    }

    public decimal PaidAmount
    {
        get;
        set;
    }

    public decimal OutstandingAmount
    {
        get;
        set;
    }

    public InvoiceStatusEnum Status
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
