using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Domain.Factories.Billings;

public static class InvoiceFactory
{
    public static Invoice Create(
        Guid tripId,
        Guid customerId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        decimal freightAmount,
        decimal gstAmount,
        string? remarks,
        string? createdBy = "System")
    {
        if (tripId == Guid.Empty)
            throw new ArgumentException(
                "Trip Id is required.");

        if (customerId == Guid.Empty)
            throw new ArgumentException(
                "Customer Id is required.");

        if (freightAmount < 0)
            throw new ArgumentException(
                "Freight amount is invalid.");

        if (gstAmount < 0)
            throw new ArgumentException(
                "GST amount is invalid.");

        return new Invoice(
            tripId,
            customerId,
            invoiceNumber,
            invoiceDate,
            dueDate,
            freightAmount,
            gstAmount,
            remarks,
            createdBy);
    }
}