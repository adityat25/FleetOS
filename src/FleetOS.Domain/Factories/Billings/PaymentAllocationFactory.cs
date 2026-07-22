using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Domain.Factories.Billings;

public static class PaymentAllocationFactory
{
    public static PaymentAllocation
        Create(
            Guid paymentId,
            Guid invoiceId,
            decimal allocatedAmount,
            string? remarks)
    {
        return new PaymentAllocation(
            paymentId,
            invoiceId,
            allocatedAmount,
            remarks);
    }
}