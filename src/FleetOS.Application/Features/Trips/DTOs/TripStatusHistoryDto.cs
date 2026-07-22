using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class TripStatusHistoryDto
{
    public Guid Id { get; set; }

    public Guid TripId { get; set; }

    public TripStatusEnum TripStatus
    {
        get;
        set;
    }

    public DateTime StatusDate
    {
        get;
        set;
    }

    public string? Remarks
    {
        get;
        set;
    }
}
