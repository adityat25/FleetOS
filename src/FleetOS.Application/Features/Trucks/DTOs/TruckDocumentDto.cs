using FleetOS.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Trucks.DTOs;

public class TruckDocumentDto
{
    public Guid Id { get; set; }

    public Guid TruckId { get; set; }

    public string TruckNumber { get; set; }
        = string.Empty;

    public TruckDocumentTypeEnum DocumentType { get; set; }

    public string DocumentNumber { get; set; }
        = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    public string? DocumentFilePath { get; set; }

    public bool IsCurrent { get; set; }

    public bool IsExpired { get; set; }

    public int RemainingDays { get; set; }
}
