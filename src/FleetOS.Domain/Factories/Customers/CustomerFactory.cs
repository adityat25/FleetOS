using FleetOS.Domain.Entities.Customers;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Factories.Customers;

public static class CustomerFactory
{
    public static Customer Create(
        string customerCode,
        string customerName,
        CustomerTypeEnum customerType,
        string? createdBy = "System")
    {
        Validate(
            customerCode,
            customerName);

        return new Customer(
            customerCode,
            customerName,
            customerType,
            createdBy);
    }

    private static void Validate(
        string customerCode,
        string customerName)
    {
        if (string.IsNullOrWhiteSpace(customerCode))
            throw new ArgumentException(
                "Customer code is required.");

        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException(
                "Customer name is required.");
    }
}