namespace FleetOS.Application.Features.Billings.DTOs;

public sealed class InvoiceDetailDto
: InvoiceDto
{
    public List<PaymentAllocationDto>
        PaymentAllocations
    {
        get;
        set;
    } = [];
}
