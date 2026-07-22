using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Drivers.DTOs;

public class DriverDocumentRequestBase
{
    public Guid DriverId
    {
        get;
        set;
    }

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

    public DateOnly ExpiryDate
    {
        get;
        set;
    }

    public string? DocumentFilePath
    {
        get;
        set;
    }
}
public class CreateDriverDocumentRequest
    : DriverDocumentRequestBase
{
}
public class UpdateDriverDocumentRequest
    : DriverDocumentRequestBase
{
    public bool IsCurrent
    {
        get;
        set;
    }
}
