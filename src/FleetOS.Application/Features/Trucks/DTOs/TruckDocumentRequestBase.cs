using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckDocumentRequestBase
{
    public Guid TruckId { get; set; }

    public TruckDocumentTypeEnum DocumentType { get; set; }

    public string DocumentNumber { get; set; }
        = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    public string? DocumentFilePath { get; set; }
}
public class CreateTruckDocumentRequest
    : TruckDocumentRequestBase
{
}
public class UpdateTruckDocumentRequest
    : TruckDocumentRequestBase
{
    public bool IsCurrent { get; set; }
}