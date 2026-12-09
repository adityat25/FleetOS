using Microsoft.Extensions.Configuration;

namespace FleetOS.Infrastructure.Services;

public sealed class FleetCalendar(IConfiguration configuration)
{
    private readonly TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(
        configuration["Fleet:TimeZone"] ?? "Asia/Kolkata");

    public DateOnly Today => LocalDate(DateTime.UtcNow);

    public DateOnly LocalDate(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));

    public DateTime UtcStart(DateOnly date) => TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(TimeOnly.MinValue), zone);
}
