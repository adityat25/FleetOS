using FleetOS.BackgroundJobs.Interfaces;

namespace FleetOS.BackgroundJobs.Jobs;

public sealed class ExpenseForecastJob
{
    private readonly IExpenseForecastService _service;

    public ExpenseForecastJob(
        IExpenseForecastService service)
    {
        _service = service;
    }

    public async Task ExecuteAsync()
    {
        await _service.GenerateForecastAsync();
    }
}