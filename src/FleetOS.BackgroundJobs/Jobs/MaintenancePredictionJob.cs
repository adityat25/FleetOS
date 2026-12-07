using FleetOS.BackgroundJobs.Interfaces;
using Hangfire;

namespace FleetOS.BackgroundJobs.Jobs;

public class MaintenancePredictionJob
{
    private readonly IMaintenancePredictionService _service;

    public MaintenancePredictionJob(
        IMaintenancePredictionService service)
    {
        _service = service;
    }

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    public async Task ExecuteAsync()
    {
        await _service.GeneratePredictionsAsync();
    }
}