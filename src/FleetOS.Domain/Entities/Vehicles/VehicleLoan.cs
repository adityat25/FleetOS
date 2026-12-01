using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;

public sealed class VehicleLoan : BaseEntity<Guid>
{
    public Guid VehicleId { get; private set; }

    public string LoanProvider { get; private set; }
        = null!;

    public decimal LoanAmount { get; private set; }

    public decimal InterestRate { get; private set; }

    public int TenureMonths { get; private set; }

    public decimal EMIAmount { get; private set; }

    public DateOnly LoanStartDate { get; private set; }

    public DateOnly LoanEndDate { get; private set; }

    public VehicleLoanStatusEnum Status
    {
        get;
        private set;
    }

    public Vehicle Vehicle
    {
        get;
        private set;
    } = null!;

    public ICollection<EMIInstallment>
        EMIInstallments
    {
        get;
        private set;
    } = [];

    private VehicleLoan()
    {
    }

    public VehicleLoan(
        Guid vehicleId,
        string loanProvider,
        decimal loanAmount,
        decimal interestRate,
        int tenureMonths,
        decimal emiAmount,
        DateOnly loanStartDate,
        DateOnly loanEndDate,
        string? createdBy = "System")
    {
        if (vehicleId == Guid.Empty)
            throw new ArgumentException();

        if (loanAmount <= 0)
            throw new ArgumentException();

        Id = Guid.NewGuid();

        VehicleId = vehicleId;

        LoanProvider = loanProvider;

        LoanAmount = loanAmount;

        InterestRate = interestRate;

        TenureMonths = tenureMonths;

        EMIAmount = emiAmount;

        LoanStartDate = loanStartDate;

        LoanEndDate = loanEndDate;

        Status =
            VehicleLoanStatusEnum.Active;

        SetCreated(createdBy);
    }

    public void Update(
        string loanProvider,
        decimal loanAmount,
        decimal interestRate,
        int tenureMonths,
        decimal emiAmount,
        DateOnly loanStartDate,
        DateOnly loanEndDate,
        string? updatedBy = "System")
    {
        LoanProvider = loanProvider;
        LoanAmount = loanAmount;
        InterestRate = interestRate;
        TenureMonths = tenureMonths;
        EMIAmount = emiAmount;
        LoanStartDate = loanStartDate;
        LoanEndDate = loanEndDate;

        SetUpdated(updatedBy);
    }

    public void ChangeStatus(
        VehicleLoanStatusEnum status,
        string? updatedBy = "System")
    {
        Status = status;

        SetUpdated(updatedBy);
    }
    
}