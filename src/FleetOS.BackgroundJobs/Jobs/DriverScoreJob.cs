using FleetOS.BackgroundJobs.Interfaces;

namespace FleetOS.BackgroundJobs.Jobs;

public sealed class DriverScoreJob
{
    private readonly IDriverScoreService _service;

    public DriverScoreJob(
        IDriverScoreService service)
    {
        _service = service;
    }

    public async Task ExecuteAsync()
    {
        await _service.CalculateScoresAsync();
    }
}