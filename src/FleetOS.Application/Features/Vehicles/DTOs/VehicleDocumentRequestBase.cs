using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleDocumentRequestBase
{
    public Guid VehicleId { get; set; }

    public VehicleDocumentTypeEnum DocumentType { get; set; }

    public string DocumentNumber { get; set; }
        = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    public string? DocumentFilePath { get; set; }
}
public class CreateVehicleDocumentRequest
    : VehicleDocumentRequestBase
{
}
public class UpdateVehicleDocumentRequest
    : VehicleDocumentRequestBase
{
    public bool IsCurrent { get; set; }
}