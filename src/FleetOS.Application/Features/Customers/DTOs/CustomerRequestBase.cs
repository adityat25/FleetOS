using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Customers.DTOs;

public class CustomerRequestBase
{
    public string CustomerName { get; set; }
        = string.Empty;

    public string? ContactPerson { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Email { get; set; }

    public string? GSTNumber { get; set; }

    public string? PANNumber { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? State { get; set; }

    public string? Pincode { get; set; }

    public CustomerTypeEnum CustomerType { get; set; }

    public string? Notes { get; set; }

    public int PaymentTermsInDays { get; set; }

    public decimal CreditLimit { get; set; }
}
public class CreateCustomerRequest
    : CustomerRequestBase
{
    public string CustomerCode { get; set; }
        = string.Empty;
}
public class UpdateCustomerRequest
    : CustomerRequestBase
{
}