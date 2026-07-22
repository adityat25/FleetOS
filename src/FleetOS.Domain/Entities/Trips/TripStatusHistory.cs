using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Trips;

public sealed class TripStatusHistory
    : BaseEntity<Guid>
{
    public Guid TripId
    {
        get;
        private set;
    }

    public TripStatusEnum TripStatus
    {
        get;
        private set;
    }

    public DateTime StatusDate
    {
        get;
        private set;
    }

    public string? Remarks
    {
        get;
        private set;
    }

    public Trip Trip
    {
        get;
        private set;
    } = null!;

    private TripStatusHistory()
    {
    }

    internal TripStatusHistory(
        Guid tripId,
        TripStatusEnum tripStatus,
        DateTime statusDate,
        string? remarks,
        string? createdBy)
    {
        Id = Guid.NewGuid();

        TripId = tripId;

        TripStatus = tripStatus;

        StatusDate = statusDate;

        Remarks = remarks;

        SetCreated(createdBy);
    }
}