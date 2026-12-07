namespace FleetOS.Application.Features.Billings.DTOs;

public class PaymentAllocationDto
{
    public Guid Id
    {
        get;
        set;
    }
    public bool IsActive { get; set; }

    public Guid PaymentId
    {
        get;
        set;
    }

    public string PaymentNumber
    {
        get;
        set;
    } = null!;

    public Guid InvoiceId
    {
        get;
        set;
    }

    public string InvoiceNumber
    {
        get;
        set;
    } = null!;

    public decimal AllocatedAmount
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