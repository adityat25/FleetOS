using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Drivers.DTOs;

public class DriverDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public string DriverCode { get; set; } = string.Empty;

    public string DriverName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string? AlternatePhoneNumber { get; set; }

    public string? Address { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public DateOnly JoiningDate { get; set; }

    [OperationalCost]
    public decimal Salary { get; set; }

    public string? EmergencyContactName { get; set; }

    public string? EmergencyContactNumber { get; set; }

    public DriverStatusEnum DriverStatus { get; set; }
}