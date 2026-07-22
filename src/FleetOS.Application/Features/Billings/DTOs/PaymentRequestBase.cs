using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Billings.DTOs;

public abstract class PaymentRequestBase
{
    public DateOnly PaymentDate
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

public sealed class CreatePaymentRequest
    : PaymentRequestBase
{
    public Guid CustomerId
    {
        get;
        set;
    }

    public decimal TotalAmount
    {
        get;
        set;
    }
}
public sealed class UpdatePaymentRequest
    : PaymentRequestBase
{
}
