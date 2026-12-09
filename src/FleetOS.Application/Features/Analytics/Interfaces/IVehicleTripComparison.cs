using FleetOS.Application.Features.Analytics.DTOs;

namespace FleetOS.Application.Features.Analytics.Interfaces;

public interface IVehicleTripComparison
{
    BookingPeriod PreviousMonth { get; }
    BookingPeriod CurrentMonth { get; }
    bool IsValid(BookingPeriod period);
    Task<VehicleTripComparisonDto> ReadAsync(VehicleTripComparisonQuery request, CancellationToken ct);
}
