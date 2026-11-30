using FleetOS.Application.Authentication;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Customers.DTOs;

public class CustomerDto
{
    public Guid Id { get; set; }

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