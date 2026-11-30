using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Billings;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Customers;

public sealed class Customer : BaseEntity<Guid>
{
    public string CustomerCode { get; private set; } = null!;

    public string CustomerName { get; private set; } = null!;

    public string? ContactPerson { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string? Email { get; private set; }

    public string? GSTNumber { get; private set; }

    public string? PANNumber { get; private set; }

    public string? Address { get; private set; }

    public string? City { get; private set; }

    public string? State { get; private set; }

    public string? Pincode { get; private set; }

    public CustomerTypeEnum CustomerType { get; private set; }

    public string? Notes { get; private set; }

    public int PaymentTermsInDays { get; private set; }

    public decimal CreditLimit { get; private set; }

    #region Navigation Properties

    public ICollection<Trip> Trips { get; private set; }
        = [];

    public ICollection<Invoice> Invoices { get; private set; }
        = [];

    public ICollection<Payment> Payments { get; private set; }
        = [];

    #endregion

    private Customer()
    {
    }

    public Customer(
        string customerCode,
        string customerName,
        CustomerTypeEnum customerType,
        string? createdBy = "System")
    {
        if (string.IsNullOrWhiteSpace(customerCode))
            throw new ArgumentException(
                "Customer code is required.");

        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException(
                "Customer name is required.");

        Id = Guid.NewGuid();

        CustomerCode = customerCode;
        CustomerName = customerName;
        CustomerType = customerType;

        SetCreated(createdBy);
    }

    public void Update(
        string customerName,
        string? contactPerson,
        string? phoneNumber,
        string? email,
        string? gstNumber,
        string? panNumber,
        string? address,
        string? city,
        string? state,
        string? pincode,
        int paymentTermsInDays,
        decimal creditLimit,
        string? notes,
        string? updatedBy = "System")
    {
        CustomerName = customerName;
        ContactPerson = contactPerson;
        PhoneNumber = phoneNumber;
        Email = email;
        GSTNumber = gstNumber;
        PANNumber = panNumber;
        Address = address;
        City = city;
        State = state;
        Pincode = pincode;
        PaymentTermsInDays = paymentTermsInDays;
        CreditLimit = creditLimit;
        Notes = notes;

        SetUpdated(updatedBy);
    }
}