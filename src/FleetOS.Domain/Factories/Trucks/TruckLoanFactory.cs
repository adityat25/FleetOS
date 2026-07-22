namespace FleetOS.Domain.Factories.Trucks;

public static class TruckLoanFactory
{
    public static TruckLoan Create(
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

        return new TruckLoan(
            truckId,
            loanProvider,
            loanAmount,
            interestRate,
            tenureMonths,
            emiAmount,
            loanStartDate,
            loanEndDate,
            createdBy);
    }
}
