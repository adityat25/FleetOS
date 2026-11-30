using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trucks;

public sealed class TruckDocument : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public TruckDocumentTypeEnum DocumentType { get; private set; }

    public string DocumentNumber { get; private set; } = null!;

    public DateOnly IssueDate { get; private set; }

    public DateOnly ExpiryDate { get; private set; }

    public string? DocumentFilePath { get; private set; }

    public bool IsCurrent { get; private set; }

    public Truck Truck { get; private set; } = null!;

    private TruckDocument()
    {
    }

    public TruckDocument(
        Guid truckId,
        TruckDocumentTypeEnum documentType,
        string documentNumber,
        DateOnly issueDate,
        DateOnly expiryDate,
        string? documentFilePath,
        string? createdBy = "System")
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

        Id = Guid.NewGuid();

        TruckId = truckId;
        DocumentType = documentType;
        DocumentNumber = documentNumber;

        IssueDate = issueDate;
        ExpiryDate = expiryDate;

        DocumentFilePath = documentFilePath;

        IsCurrent = true;

        SetCreated(createdBy);
    }

    public void Update(
        string documentNumber,
        DateOnly issueDate,
        DateOnly expiryDate,
        string? documentFilePath,
        string? updatedBy = "System")
    {
        DocumentNumber = documentNumber;
        IssueDate = issueDate;
        ExpiryDate = expiryDate;
        DocumentFilePath = documentFilePath;

        SetUpdated(updatedBy);
    }

    public void ChangeCurrentStatus(
        bool isCurrent,
        string? updatedBy = "System")
    {
        IsCurrent = isCurrent;

        SetUpdated(updatedBy);
    }

    public bool IsExpired()
    {
        return ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow);
    }

    public int RemainingDays()
    {
        return ExpiryDate.DayNumber
            - DateOnly.FromDateTime(DateTime.UtcNow)
                .DayNumber;
    }

    public void MarkAsDeleted(
        string? updatedBy = "System")
    {
        SoftDelete(updatedBy);
    }
}