namespace FleetOS.Application.Features.Billing.Invoices.DTOs;

public abstract class InvoiceRequestBase
{
    public Guid TripId
    {
        get;
        set;
    }

    public Guid CustomerId
    {
        get;
        set;
    }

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

    public string? Remarks
    {
        get;
        set;
    }
}
public sealed class CreateInvoiceRequest
    : InvoiceRequestBase
{
}

public sealed class UpdateInvoiceRequest
    : InvoiceRequestBase
{
}
