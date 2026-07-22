using FleetOS.BackgroundJobs.Interfaces;

namespace FleetOS.BackgroundJobs.Jobs
{
    public class FuelAnalyticsJob
    {
        private readonly IFuelAnalyticsService _service;

        public FuelAnalyticsJob(
            IFuelAnalyticsService service)
        {
            _service = service;
        }

        public async Task ExecuteAsync()
        {
            await _service.GenerateAnalyticsAsync();
        }
    }
}
