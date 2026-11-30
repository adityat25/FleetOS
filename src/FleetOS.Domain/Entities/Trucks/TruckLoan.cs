using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trucks;
using FleetOS.Domain.Enums;

public sealed class TruckLoan : BaseEntity<Guid>
{
    public Guid TruckId { get; private set; }

    public string LoanProvider { get; private set; }
        = null!;

    public decimal LoanAmount { get; private set; }

    public decimal InterestRate { get; private set; }

    public int TenureMonths { get; private set; }

    public decimal EMIAmount { get; private set; }

    public DateOnly LoanStartDate { get; private set; }

    public DateOnly LoanEndDate { get; private set; }

    public TruckLoanStatusEnum Status
    {
        get;
        private set;
    }

    public Truck Truck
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

    private TruckLoan()
    {
    }

    public TruckLoan(
        Guid truckId,
        string loanProvider,
        decimal loanAmount,
        decimal interestRate,
        int tenureMonths,
        decimal emiAmount,
        DateOnly loanStartDate,
        DateOnly loanEndDate,
        string? createdBy = "System")
    {
        if (truckId == Guid.Empty)
            throw new ArgumentException();

        if (loanAmount <= 0)
            throw new ArgumentException();

        Id = Guid.NewGuid();

        TruckId = truckId;

        LoanProvider = loanProvider;

        LoanAmount = loanAmount;

        InterestRate = interestRate;

        TenureMonths = tenureMonths;

        EMIAmount = emiAmount;

        LoanStartDate = loanStartDate;

        LoanEndDate = loanEndDate;

        Status =
            TruckLoanStatusEnum.Active;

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
        TruckLoanStatusEnum status,
        string? updatedBy = "System")
    {
        Status = status;

        SetUpdated(updatedBy);
    }
    
}