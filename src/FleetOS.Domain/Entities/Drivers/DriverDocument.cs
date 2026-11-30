using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Drivers;

public sealed class DriverDocument : BaseEntity<Guid>
{
    public Guid DriverId { get; private set; }

    public DriverDocumentTypeEnum DocumentType { get; private set; }

    public string DocumentNumber { get; private set; }
        = null!;

    public DateOnly IssueDate { get; private set; }

    public DateOnly? ExpiryDate { get; private set; }

    public string? DocumentPath { get; private set; }

    public bool IsCurrent { get; private set; }

    public Driver Driver { get; private set; }
        = null!;

    private DriverDocument()
    {
    }

    public DriverDocument(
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

        Id = Guid.NewGuid();

        DriverId = driverId;
        DocumentType = documentType;
        DocumentNumber = documentNumber;

        IssueDate = issueDate;
        ExpiryDate = expiryDate;

        DocumentPath = documentFilePath;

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
        DocumentPath = documentFilePath;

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
        return ExpiryDate is { } expiryDate && expiryDate < DateOnly.FromDateTime(DateTime.UtcNow);
    }

    public int? RemainingDays()
    {
        return ExpiryDate?.DayNumber - DateOnly.FromDateTime(DateTime.UtcNow).DayNumber;
    }

    public void MarkAsDeleted(
        string? updatedBy = "System")
    {
        SoftDelete(updatedBy);
    }
}
