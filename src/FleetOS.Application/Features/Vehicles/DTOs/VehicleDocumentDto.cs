using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public class VehicleDocumentDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public Guid VehicleId { get; set; }

    public string VehicleNumber { get; set; }
        = string.Empty;

    public VehicleDocumentTypeEnum DocumentType { get; set; }

    public string DocumentNumber { get; set; }
        = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    public string? DocumentFilePath { get; set; }

    public bool IsCurrent { get; set; }

    public bool IsExpired { get; set; }

    public int RemainingDays { get; set; }
}
