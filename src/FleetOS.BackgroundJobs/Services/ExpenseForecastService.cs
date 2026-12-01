using FleetOS.Application.Repositories;
using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Entities.Analytics;

namespace FleetOS.BackgroundJobs.Services;

public sealed class ExpenseForecastService
    : IExpenseForecastService
{
    private readonly IVehicleRepository _vehicleRepository;
    private readonly IRepository<ExpenseForecast> _expenseForecasts;
    private readonly IUnitOfWork _unitOfWork;

    public ExpenseForecastService(
        IVehicleRepository vehicleRepository,
        IRepository<ExpenseForecast> expenseForecasts,
        IUnitOfWork unitOfWork)
    {
        _vehicleRepository = vehicleRepository;
        _expenseForecasts = expenseForecasts;
        _unitOfWork = unitOfWork;
    }

    public async Task GenerateForecastAsync()
    {
        var forecastDate =
            DateTime.UtcNow;

        var vehicles =
            await _vehicleRepository.ListWithExpensesAsync();

        foreach (var vehicle in vehicles)
        {
            var monthlyExpenses =
                new List<decimal>();

            for (int i = 1; i <= 6; i++)
            {
                var month =
                    forecastDate.AddMonths(-i);

                var fuelExpense =
                    vehicle.FuelEntries
                        .Where(x =>
                            x.FuelDate.Year == month.Year &&
                            x.FuelDate.Month == month.Month)
                        .Sum(x => x.TotalAmount);

                var serviceExpense =
                    vehicle.ServiceHistories
                        .Where(x =>
                            x.ServiceDate.Year == month.Year &&
                            x.ServiceDate.Month == month.Month)
                        .Sum(x => x.ServiceCost);

                var emiExpense =
                    vehicle.VehicleLoans
                        .SelectMany(x =>
                            x.EMIInstallments)
                        .Where(x =>
                            x.DueDate.Year == month.Year &&
                            x.DueDate.Month == month.Month)
                        .Sum(x => x.EMIAmount);

                monthlyExpenses.Add(
                    fuelExpense +
                    serviceExpense +
                    emiExpense);
            }

            if (!monthlyExpenses.Any())
            {
                continue;
            }

            var predictedExpense =
                monthlyExpenses.Average();

            var confidence =
                CalculateConfidence(
                    monthlyExpenses);

            var nextMonth =
                forecastDate.AddMonths(1);

            var existingForecast =
                await _expenseForecasts.FindAsync(x =>
                        x.VehicleId == vehicle.Id &&
                        x.ForecastYear == nextMonth.Year &&
                        x.ForecastMonth == nextMonth.Month);

            if (existingForecast is null)
            {
                var forecast =
                    new ExpenseForecast(
                        vehicle.Id,
                        nextMonth.Year,
                        nextMonth.Month,
                        predictedExpense,
                        confidence,
                        "System");

                await _expenseForecasts.AddAsync(forecast);
            }
            else
            {
                existingForecast
                    .UpdateForecast(
                        predictedExpense,
                        confidence,
                        "System");
            }
        }

        await _unitOfWork.SaveChangesAsync();
    }

    private static decimal CalculateConfidence(
        List<decimal> expenses)
    {
        if (expenses.Count <= 1)
        {
            return 100;
        }

        var average =
            expenses.Average();

        if (average <= 0)
        {
            return 0;
        }

        var variance =
            expenses
                .Average(x =>
                    Math.Pow(
                        (double)(x - average),
                        2));

        var stdDeviation =
            Math.Sqrt(
                variance);

        var coefficient =
            stdDeviation /
            (double)average;

        var confidence =
            100 -
            (decimal)(coefficient * 100);

        confidence =
            Math.Max(
                0,
                Math.Min(
                    100,
                    confidence));

        return
            Math.Round(
                confidence,
                2);
    }
}