using FleetOS.Domain.Entities.Drivers;
using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Domain.Factories.Drivers;

public static class DriverDocumentFactory
{
    public static DriverDocument Create(
        Guid driverId,
        DriverDocumentTypeEnum documentType,
        string documentNumber,
        DateOnly issueDate,
        DateOnly expiryDate,
        string? documentFilePath,
        string? createdBy = "System")
    {
        if (driverId == Guid.Empty)
            throw new ArgumentException(
                "Driver is required.");

        if (string.IsNullOrWhiteSpace(
                documentNumber))
            throw new ArgumentException(
                "Document number is required.");

        if (expiryDate < issueDate)
            throw new ArgumentException(
                "Expiry Date is invalid.");

        return new DriverDocument(
            driverId,
            documentType,
            documentNumber,
            issueDate,
            expiryDate,
            documentFilePath,
            createdBy);
    }
}
