using System.Data;
using System.Text.Json;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Billings;

internal sealed class FleetCashForecastService(FleetDbContext db, FleetCalendar calendar) : IFleetCashForecastService
{
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web);

    public Task<CashForecastInputs> SourcesAsync(CancellationToken ct) => SourcesAsync(calendar.Today, ct);

    private async Task<CashForecastInputs> SourcesAsync(DateOnly today, CancellationToken ct)
    {
        var from = new DateOnly(today.Year, today.Month, 1).AddMonths(1);
        var until = from.AddMonths(1);
        var installments = await db.EMIs.AsNoTracking()
            .Where(x => (x.VehicleLoan.Status == VehicleLoanStatusEnum.Active || x.VehicleLoan.Status == VehicleLoanStatusEnum.Defaulted) &&
                x.DueDate < until && x.PaidAmount < x.EMIAmount + x.PenaltyAmount)
            .OrderBy(x => x.DueDate).ThenBy(x => x.Id)
            .Select(x => new CashForecastSource(x.Id, x.VehicleLoan.VehicleId,
                x.VehicleLoan.LoanProvider + " · " + x.VehicleLoan.Vehicle.VehicleNumber,
                x.DueDate, x.EMIAmount + x.PenaltyAmount - x.PaidAmount, x.DueDate < today))
            .ToListAsync(ct);
        var receipts = await ReceivableBalances.Open(db, today).OrderBy(x => x.DueDate).ThenBy(x => x.InvoiceId)
            .Select(x => new CashForecastSource(x.InvoiceId, null, x.InvoiceNumber + " · " + x.CustomerName,
                x.DueDate, x.Outstanding, x.IsOverdue)).ToListAsync(ct);
        var issues = await db.VehicleLoans.AsNoTracking().Where(loan => (loan.Status == VehicleLoanStatusEnum.Active || loan.Status == VehicleLoanStatusEnum.Defaulted) &&
            loan.LoanStartDate < until && loan.LoanEndDate >= today &&
            !loan.EMIInstallments.Any(x => x.DueDate >= from && x.DueDate < until))
            .Select(loan => loan.LoanProvider + " · " + loan.Vehicle.VehicleNumber)
            .ToListAsync(ct);
        return new(from, until, installments, receipts, issues.Select(label => $"Check the next-month EMI schedule for {label}.").ToList());
    }

    public async Task<Result<FleetCashForecastDto>> CalculateAsync(FleetCashForecastInput input, bool publish,
        string actor, CancellationToken ct)
    {
        if (publish && (input.SnapshotId is null || input.SnapshotId == Guid.Empty))
            return Result<FleetCashForecastDto>.Failure("Provide a unique snapshot ID for publication.");
        if (input.Receipts.Select(x => x.SourceId).Distinct().Count() != input.Receipts.Count ||
            input.Arrears.Select(x => x.SourceId).Distinct().Count() != input.Arrears.Count ||
            input.OperatingPayments.Select(x => x.SourceReference.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count()
                != input.OperatingPayments.Count ||
            input.OperatingPayments.Any(x => string.IsNullOrWhiteSpace(x.SourceReference) || x.Amount <= 0 ||
                x.Amount > 1_000_000_000_000m || decimal.Round(x.Amount, 2) != x.Amount) ||
            decimal.Round(input.OpeningBalance, 2) != input.OpeningBalance)
            return Result<FleetCashForecastDto>.Failure("Use unique sources and positive payment amounts in INR with up to two decimal places.");

        if (publish && await GetSnapshotAsync(input.SnapshotId!.Value, ct) is { } existing)
            return ExistingSnapshot(existing, input);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var asOf = DateTime.UtcNow;
        var sources = await SourcesAsync(calendar.LocalDate(asOf), ct);
        var receiptDates = input.Receipts.ToDictionary(x => x.SourceId, x => x.Date);
        var arrearsDates = input.Arrears.ToDictionary(x => x.SourceId, x => x.Date);
        var selectedVehicles = input.OperatingPayments.Where(x => x.VehicleId.HasValue)
            .Select(x => x.VehicleId!.Value).Distinct().ToArray();
        var haveVehicles = await db.Vehicles.CountAsync(x => selectedVehicles.Contains(x.Id), ct);
        if (haveVehicles != selectedVehicles.Length ||
            input.OperatingPayments.Any(x => x.PaymentDate is { } date && !Within(date, sources)) ||
            input.Receipts.Any(x => !Within(x.Date, sources) || sources.Receivables.All(s => s.SourceId != x.SourceId)) ||
            input.Arrears.Any(x => !Within(x.Date, sources) ||
                sources.Installments.All(s => s.SourceId != x.SourceId || s.DueDate >= sources.From)))
            return Result<FleetCashForecastDto>.Failure("Refresh the available sources and use dates within the forecast month.");

        var delay = input.Scenario == "Conservative" ? input.CollectionDelayDays : 0;
        var lines = new List<CashForecastLine>();
        foreach (var emi in sources.Installments)
        {
            var date = emi.DueDate >= sources.From ? emi.DueDate : arrearsDates.GetValueOrDefault(emi.SourceId, DateOnly.MinValue);
            lines.Add(new(emi.SourceId, emi.VehicleId, "Installment",
                emi.DueDate < sources.From ? "Financing arrears" : "Financing", emi.Label,
                emi.Amount, emi.DueDate, date == DateOnly.MinValue ? null : date, false, false));
        }
        foreach (var invoice in sources.Receivables)
        {
            var date = receiptDates.TryGetValue(invoice.SourceId, out var expected) ? expected.AddDays(delay) : (DateOnly?)null;
            lines.Add(new(invoice.SourceId, null, "Invoice", invoice.IsOverdue ? "Overdue receipt" : "Receipt",
                invoice.Label, invoice.Amount, invoice.DueDate, date, true, true));
        }
        foreach (var payment in input.OperatingPayments)
        {
            if (payment.Category == "Breakdown reserve" && input.Scenario != "Conservative")
                continue;
            lines.Add(new(null, payment.VehicleId, "Planner", payment.Category, payment.SourceReference.Trim(),
                payment.Amount, null, payment.PaymentDate, false, true));
        }

        var dated = lines.Where(x => x.CashDate.HasValue && Within(x.CashDate.Value, sources)).ToList();
        var days = new List<CashForecastDay>();
        var balance = input.OpeningBalance;
        var daily = dated.GroupBy(x => x.CashDate!.Value).ToDictionary(group => group.Key,
            group => (In: group.Where(x => x.IsInflow).Sum(x => x.Amount), Out: group.Where(x => !x.IsInflow).Sum(x => x.Amount)));
        var low = balance;
        var lowDate = sources.From;
        for (var day = sources.From; day < sources.Until; day = day.AddDays(1))
        {
            var movement = daily.GetValueOrDefault(day);
            var afterOutflows = balance - movement.Out;
            if (afterOutflows < low)
            {
                low = afterOutflows;
                lowDate = day;
            }
            balance = afterOutflows + movement.In;
            days.Add(new(day, movement.In, movement.Out, afterOutflows, balance));
        }

        var budget = lines.Where(x => x.Source == "Planner").GroupBy(x => new { x.VehicleId, x.Category })
            .Select(group => new OperatingBudgetLine(group.Key.VehicleId, group.Key.Category, group.Sum(x => x.Amount)))
            .OrderBy(x => x.VehicleId).ThenBy(x => x.Category).ToList();
        var coverage = sources.Coverage.ToList();
        coverage.Add("Operating budget uses planner-entered amounts for activity, maintenance, crew, and other recurring costs.");
        if (lines.Any(x => x.CashDate is null))
            coverage.Add("Undated receipts and outflows are listed separately from the daily cash balance.");
        if (lines.Any(x => x.CashDate >= sources.Until))
            coverage.Add("Receipts delayed beyond the month are listed with their revised dates.");
        var result = new FleetCashForecastDto(publish ? input.SnapshotId : null, asOf, sources.From, sources.Until, "INR",
            input, dated.Where(x => x.IsInflow).Sum(x => x.Amount), dated.Where(x => !x.IsInflow).Sum(x => x.Amount),
            lines.Where(x => x.IsInflow && x.CashDate is null).Sum(x => x.Amount),
            lines.Where(x => !x.IsInflow && x.CashDate is null).Sum(x => x.Amount),
            lines.Where(x => x.Category == "Financing").Sum(x => x.Amount),
            lines.Where(x => x.Category == "Financing arrears").Sum(x => x.Amount),
            low, lowDate, Math.Max(0, -low), days, lines, budget, coverage);

        if (publish)
        {
            db.FleetCashForecastSnapshots.Add(new FleetCashForecastSnapshot
            {
                Id = input.SnapshotId!.Value, From = sources.From, AsOf = asOf,
                Scenario = input.Scenario, PublishedBy = actor, Payload = JsonSerializer.Serialize(result, SnapshotJson)
            });
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException error) when (error.InnerException is SqlException { Number: 2601 or 2627 })
            {
                await transaction.RollbackAsync(ct);
                var previous = await GetSnapshotAsync(input.SnapshotId.Value, ct);
                if (previous is not null)
                    return ExistingSnapshot(previous, input);
                throw;
            }
        }

        await transaction.CommitAsync(ct);
        return Result<FleetCashForecastDto>.Ok(result);
    }

    public async Task<FleetCashForecastDto?> GetSnapshotAsync(Guid id, CancellationToken ct)
    {
        var payload = await db.FleetCashForecastSnapshots.AsNoTracking().Where(x => x.Id == id)
            .Select(x => x.Payload).SingleOrDefaultAsync(ct);
        return payload is null ? null : JsonSerializer.Deserialize<FleetCashForecastDto>(payload, SnapshotJson);
    }

    public Task<List<CashForecastSnapshotSummary>> ListSnapshotsAsync(CancellationToken ct) =>
        db.FleetCashForecastSnapshots.AsNoTracking().OrderByDescending(x => x.AsOf).ThenBy(x => x.Id).Take(30)
            .Select(x => new CashForecastSnapshotSummary(x.Id, x.From, x.Scenario, DateTime.SpecifyKind(x.AsOf, DateTimeKind.Utc)))
            .ToListAsync(ct);

    private static bool Within(DateOnly date, CashForecastInputs sources) => date >= sources.From && date < sources.Until;

    private static Result<FleetCashForecastDto> ExistingSnapshot(FleetCashForecastDto existing, FleetCashForecastInput input) =>
        JsonSerializer.Serialize(existing.Assumptions, SnapshotJson) == JsonSerializer.Serialize(input, SnapshotJson)
            ? Result<FleetCashForecastDto>.Ok(existing)
            : Result<FleetCashForecastDto>.Failure("That snapshot ID is already used by different forecast assumptions.");
}
