using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Drivers.DTOs;

public class DriverDocumentDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public Guid DriverId { get; set; }

    public string DriverName { get; set; }
        = string.Empty;

    public DriverDocumentTypeEnum DocumentType
    {
        get;
        set;
    }

    public string DocumentNumber
    {
        get;
        set;
    } = string.Empty;

    public DateOnly IssueDate
    {
        get;
        set;
    }

    public DateOnly? ExpiryDate
    {
        get;
        set;
    }

    public string? DocumentFilePath
    {
        get;
        set;
    }

    public bool IsCurrent
    {
        get;
        set;
    }

    public bool IsExpired
    {
        get;
        set;
    }

    public int? RemainingDays
    {
        get;
        set;
    }
}
