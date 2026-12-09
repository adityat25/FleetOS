using System.ComponentModel.DataAnnotations;

namespace FleetOS.Application.Features.Billings.DTOs;

public sealed record ForecastTiming(Guid SourceId, DateOnly Date);
public sealed record PlannedOperatingPayment(
    [Required, StringLength(180)] string SourceReference,
    [Required, RegularExpression("^(Fuel|Trip costs|Maintenance|Crew|Fixed|Shared|Breakdown reserve)$")] string Category,
    Guid? VehicleId, decimal Amount, DateOnly? PaymentDate);

public sealed class FleetCashForecastInput
{
    public Guid? SnapshotId { get; init; }
    [Range(typeof(decimal), "-1000000000000", "1000000000000")] public decimal OpeningBalance { get; init; }
    [Required, RegularExpression("^(Base|Conservative)$")] public string Scenario { get; init; } = "Base";
    [Range(0, 90)] public int CollectionDelayDays { get; init; }
    [MaxLength(1000)] public IReadOnlyList<ForecastTiming> Receipts { get; init; } = [];
    [MaxLength(1000)] public IReadOnlyList<ForecastTiming> Arrears { get; init; } = [];
    [MaxLength(200)] public IReadOnlyList<PlannedOperatingPayment> OperatingPayments { get; init; } = [];
}

public sealed record CashForecastSource(Guid SourceId, Guid? VehicleId, string Label, DateOnly DueDate, decimal Amount, bool IsOverdue);
public sealed record CashForecastInputs(DateOnly From, DateOnly Until,
    IReadOnlyList<CashForecastSource> Installments, IReadOnlyList<CashForecastSource> Receivables,
    IReadOnlyList<string> Coverage);

public sealed record CashForecastLine(Guid? SourceId, Guid? VehicleId, string Source, string Category, string Label,
    decimal Amount, DateOnly? DueDate, DateOnly? CashDate, bool IsInflow, bool IsEstimated);
public sealed record CashForecastDay(DateOnly Date, decimal Receipts, decimal Outflows,
    decimal BalanceBeforeReceipts, decimal ClosingBalance);
public sealed record OperatingBudgetLine(Guid? VehicleId, string Category, decimal Amount);

public sealed record FleetCashForecastDto(Guid? Id, DateTime AsOf, DateOnly From, DateOnly Until, string Currency,
    FleetCashForecastInput Assumptions, decimal DatedReceipts, decimal DatedOutflows,
    decimal UndatedReceipts, decimal UndatedOutflows, decimal FinancingDue, decimal FinancingArrears,
    decimal MinimumBalance, DateOnly MinimumBalanceDate, decimal PeakShortfall,
    IReadOnlyList<CashForecastDay> Days, IReadOnlyList<CashForecastLine> Lines,
    IReadOnlyList<OperatingBudgetLine> OperatingBudget, IReadOnlyList<string> Coverage);

public sealed record CashForecastFacts(Guid SnapshotId, DateOnly From, DateOnly Until, DateTime AsOf, string Currency,
    string Scenario, decimal OpeningCash, int CollectionDelayDays, decimal FinancingDue, decimal FinancingArrears,
    decimal DatedReceipts, decimal DatedOutflows, decimal UndatedReceipts, decimal UndatedOutflows,
    decimal MinimumBalance, DateOnly MinimumBalanceDate, decimal PeakShortfall, IReadOnlyList<string> Coverage);

public sealed record CashForecastSnapshotSummary(Guid Id, DateOnly From, string Scenario, DateTime AsOf);
