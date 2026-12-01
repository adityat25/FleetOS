using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Trips;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Drivers;

public sealed class Driver : BaseEntity<Guid>
{
    public string DriverCode { get; private set; } = null!;

    public string DriverName { get; private set; } = null!;

    public string PhoneNumber { get; private set; } = null!;

    public string? AlternatePhoneNumber { get; private set; }

    public string? Address { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public DateOnly JoiningDate { get; private set; }

    public decimal Salary { get; private set; }

    public string? EmergencyContactName { get; private set; }

    public string? EmergencyContactNumber { get; private set; }

    public DriverStatusEnum DriverStatus { get; private set; }
    public ICollection<DriverScore>
    DriverScores
    { get; set; }
    = new List<DriverScore>();

    #region Navigation Properties

    public ICollection<Trip> Trips { get; private set; }
        = [];

    public ICollection<FuelEntry> FuelEntries { get; private set; }
        = [];

    public ICollection<DriverDocument> DriverDocuments { get; private set; }
        = [];

    public ICollection<DriverAssignment> DriverAssignments { get; private set; }
        = [];

    #endregion

    private Driver()
    {
    }

    public Driver(
        string driverCode,
        string driverName,
        string phoneNumber,
        DateOnly joiningDate,
        decimal salary,
        string? createdBy = "System")
    {
        if (string.IsNullOrWhiteSpace(driverCode))
            throw new ArgumentException("Driver code is required.");

        if (string.IsNullOrWhiteSpace(driverName))
            throw new ArgumentException("Driver name is required.");

        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new ArgumentException("Phone number is required.");

        if (salary < 0)
            throw new ArgumentException("Salary cannot be negative.");

        Id = Guid.NewGuid();

        DriverCode = driverCode;
        DriverName = driverName;
        PhoneNumber = phoneNumber;
        JoiningDate = joiningDate;
        Salary = salary;

        DriverStatus = DriverStatusEnum.Available;

        SetCreated(createdBy);
    }

    public void Update(
        string driverName,
        string phoneNumber,
        string? alternatePhoneNumber,
        string? address,
        DateOnly? dateOfBirth,
        decimal salary,
        string? emergencyContactName,
        string? emergencyContactNumber,
        string? updatedBy = "System")
    {
        DriverName = driverName;
        PhoneNumber = phoneNumber;
        AlternatePhoneNumber = alternatePhoneNumber;
        Address = address;
        DateOfBirth = dateOfBirth;
        Salary = salary;
        EmergencyContactName = emergencyContactName;
        EmergencyContactNumber = emergencyContactNumber;

        SetUpdated(updatedBy);
    }

    public void ChangeStatus(
        DriverStatusEnum status,
        string? updatedBy = "System")
    {
        DriverStatus = status;

        SetUpdated(updatedBy);
    }

    public void MarkAsDeleted(
        string? updatedBy = "System")
    {
        SoftDelete(updatedBy);
    }
}