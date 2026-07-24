using FleetOS.BackgroundJobs.Interfaces;

namespace FleetOS.BackgroundJobs.Jobs;

public class MaintenancePredictionJob
{
    private readonly IMaintenancePredictionService _service;

    public MaintenancePredictionJob(
        IMaintenancePredictionService service)
    {
        _service = service;
    }

    public async Task ExecuteAsync()
    {
        await _service.GeneratePredictionsAsync();
    }
}