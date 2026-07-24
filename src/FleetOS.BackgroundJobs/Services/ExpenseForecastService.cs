using FleetOS.BackgroundJobs.Interfaces;
using FleetOS.Domain.Factories.Analytics;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.BackgroundJobs.Services;

public sealed class ExpenseForecastService
    : IExpenseForecastService
{
    private readonly FleetDbContext _context;

    public ExpenseForecastService(
        FleetDbContext context)
    {
        _context = context;
    }

    public async Task GenerateForecastAsync()
    {
        var forecastDate =
            DateTime.UtcNow;

        var trucks =
            await _context.Trucks
                .Include(x => x.FuelEntries)
                .Include(x => x.ServiceHistories)
                .Include(x => x.TruckLoans)
                    .ThenInclude(x => x.EMIInstallments)
                .ToListAsync();

        foreach (var truck in trucks)
        {
            var monthlyExpenses =
                new List<decimal>();

            for (int i = 1; i <= 6; i++)
            {
                var month =
                    forecastDate.AddMonths(-i);

                var fuelExpense =
                    truck.FuelEntries
                        .Where(x =>
                            x.FuelDate.Year == month.Year &&
                            x.FuelDate.Month == month.Month)
                        .Sum(x => x.TotalAmount);

                var serviceExpense =
                    truck.ServiceHistories
                        .Where(x =>
                            x.ServiceDate.Year == month.Year &&
                            x.ServiceDate.Month == month.Month)
                        .Sum(x => x.ServiceCost);

                var emiExpense =
                    truck.TruckLoans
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
                await _context
                    .ExpenseForecasts
                    .FirstOrDefaultAsync(x =>
                        x.TruckId == truck.Id &&
                        x.ForecastYear == nextMonth.Year &&
                        x.ForecastMonth == nextMonth.Month);

            if (existingForecast is null)
            {
                var forecast =
                    ExpenseForecastFactory.Create(
                        truck.Id,
                        nextMonth.Year,
                        nextMonth.Month,
                        predictedExpense,
                        confidence,
                        "System");

                _context.ExpenseForecasts
                    .Add(forecast);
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

        await _context.SaveChangesAsync();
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