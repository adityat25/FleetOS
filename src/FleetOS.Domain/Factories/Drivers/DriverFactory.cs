using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Domain.Factories.Drivers;

public static class DriverFactory
{
    public static Driver Create(
        string driverCode,
        string driverName,
        string phoneNumber,
        DateOnly joiningDate,
        decimal salary,
        string? createdBy = "System")
    {
        Validate(
            driverCode,
            driverName,
            phoneNumber,
            salary);

        return new Driver(
            driverCode,
            driverName,
            phoneNumber,
            joiningDate,
            salary,
            createdBy);
    }

    private static void Validate(
        string driverCode,
        string driverName,
        string phoneNumber,
        decimal salary)
    {
        if (string.IsNullOrWhiteSpace(driverCode))
            throw new ArgumentException("Driver code is required.");

        if (string.IsNullOrWhiteSpace(driverName))
            throw new ArgumentException("Driver name is required.");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number is required.");

        if (salary < 0)
            throw new ArgumentException("Salary cannot be negative.");
    }
}
