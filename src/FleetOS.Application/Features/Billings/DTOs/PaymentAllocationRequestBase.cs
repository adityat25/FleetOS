namespace FleetOS.Application.Features.Billings.DTOs;

public class PaymentAllocationRequestBase
{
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

public sealed class CreatePaymentAllocationRequest
    : PaymentAllocationRequestBase
{
    public Guid PaymentId
    {
        get;
        set;
    }

    public Guid InvoiceId
    {
        get;
        set;
    }
}
public sealed class UpdatePaymentAllocationRequest
    : PaymentAllocationRequestBase
{
}
