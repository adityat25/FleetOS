namespace FleetOS.BackgroundJobs.Interfaces
{
    public interface IMaintenancePredictionService
    {
        Task GeneratePredictionsAsync();
    }
}
