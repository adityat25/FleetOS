using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories;

public static class PaymentFactory
{
    public static Payment Create(
        Guid customerId,
        string paymentNumber,
        DateOnly paymentDate,
        decimal totalAmount,
        PaymentModeEnum paymentMode,
        string? referenceNumber,
        string? remarks,
        string? createdBy = "System")
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException(
                "Customer is required.");
        }

        if (totalAmount <= 0)
        {
            throw new ArgumentException(
                "Payment amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(
                paymentNumber))
        {
            throw new ArgumentException(
                "Payment number is required.");
        }

        return new Payment(
            customerId,
            paymentNumber,
            paymentDate,
            totalAmount,
            paymentMode,
            referenceNumber,
            remarks,
            createdBy);
    }
}