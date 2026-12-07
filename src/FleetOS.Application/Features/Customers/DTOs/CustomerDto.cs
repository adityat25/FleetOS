using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Customers.DTOs;

public class CustomerDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public string CustomerCode { get; set; }
        = string.Empty;

    public string CustomerName { get; set; }
        = string.Empty;

    public string? ContactPerson { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Email { get; set; }

    public CustomerTypeEnum CustomerType { get; set; }

    [OperationalCost]
    public int PaymentTermsInDays { get; set; }

    [OperationalCost]
    public decimal CreditLimit { get; set; }
}

public sealed class CustomerDetailDto : CustomerDto
{
    [OperationalCost]
    public string? GSTNumber { get; set; }

    [OperationalCost]
    public string? PANNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Pincode { get; set; }
    public string? Notes { get; set; }
}
