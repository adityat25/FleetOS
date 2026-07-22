using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Models;

namespace FleetOS.Application.Features.Analytics.Interfaces
{
    public interface IAnalyticsService
    {
        Task<Result<
            IReadOnlyCollection<
                FuelConsumptionDto>>>
            GetFuelConsumptionAsync(
                CancellationToken cancellationToken);

        Task<Result<
            IReadOnlyCollection<
                FuelCostDto>>>
            GetFuelCostAsync(
                CancellationToken cancellationToken);

        Task<Result<
            IReadOnlyCollection<
                TripProfitabilityDto>>>
            GetTripProfitabilityAsync(
                CancellationToken cancellationToken);

        Task<Result<
            IReadOnlyCollection<
                DriverScoreDto>>>
            GetDriverScoresAsync(
                CancellationToken cancellationToken);

        Task<Result<FleetKpiDto>>
            GetFleetKpisAsync(
                CancellationToken cancellationToken);
    }
}
