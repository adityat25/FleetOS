using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Trucks;

public static class TruckDocumentFactory
{
    public static TruckDocument Create(
        Guid truckId,
        TruckDocumentTypeEnum documentType,
        string documentNumber,
        DateOnly issueDate,
        DateOnly expiryDate,
        string? documentFilePath,
        string? createdBy = "System")
    {
        Validate(
            truckId,
            documentNumber,
            issueDate,
            expiryDate);

        return new TruckDocument(
            truckId,
            documentType,
            documentNumber,
            issueDate,
            expiryDate,
            documentFilePath,
            createdBy);
    }

    private static void Validate(
        Guid truckId,
        string documentNumber,
        DateOnly issueDate,
        DateOnly expiryDate)
    {
        if (truckId == Guid.Empty)
            throw new ArgumentException(
                "Truck is required.");

        if (string.IsNullOrWhiteSpace(documentNumber))
            throw new ArgumentException(
                "Document number is required.");

        if (expiryDate < issueDate)
            throw new ArgumentException(
                "Expiry date cannot be before issue date.");
    }
}