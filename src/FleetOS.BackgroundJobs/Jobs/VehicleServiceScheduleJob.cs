using FleetOS.Application.Features.Vehicles.Interfaces;
using Hangfire;

namespace FleetOS.BackgroundJobs.Jobs;

public sealed class VehicleServiceScheduleJob(IMaintenanceScheduleService service)
{
    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    public Task ExecuteAsync(bool pendingOnly, CancellationToken ct) => service.RefreshAsync(pendingOnly, ct);
}
