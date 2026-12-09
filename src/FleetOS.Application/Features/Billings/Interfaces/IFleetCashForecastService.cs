using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Billings.Interfaces;

public interface IFleetCashForecastService
{
    Task<CashForecastInputs> SourcesAsync(CancellationToken ct);
    Task<Result<FleetCashForecastDto>> CalculateAsync(FleetCashForecastInput input, bool publish, string actor, CancellationToken ct);
    Task<FleetCashForecastDto?> GetSnapshotAsync(Guid id, CancellationToken ct);
    Task<List<CashForecastSnapshotSummary>> ListSnapshotsAsync(CancellationToken ct);
}
