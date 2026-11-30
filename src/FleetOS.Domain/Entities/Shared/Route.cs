using FleetOS.Domain.Common;
using FleetOS.Domain.Entities.Trips;

namespace FleetOS.Domain.Entities.Shared;

public sealed class Route : BaseEntity<Guid>
{
    public string RouteCode { get; private set; } = null!;

    public string SourceLocation { get; private set; } = null!;

    public string DestinationLocation { get; private set; } = null!;

    public decimal DistanceKm { get; private set; }

    public ICollection<Trip> Trips { get; private set; }
        = [];

    private Route()
    {
    }

    public Route(
        string routeCode,
        string sourceLocation,
        string destinationLocation,
        decimal distanceKm,
        string? createdBy = "System")
    {
        if (string.IsNullOrWhiteSpace(routeCode))
        {
            throw new ArgumentException(
                "Route code is required.");
        }

        if (string.IsNullOrWhiteSpace(sourceLocation))
        {
            throw new ArgumentException(
                "Source location is required.");
        }

        if (string.IsNullOrWhiteSpace(destinationLocation))
        {
            throw new ArgumentException(
                "Destination location is required.");
        }

        if (distanceKm <= 0)
        {
            throw new ArgumentException(
                "Distance must be greater than zero.");
        }

        Id = Guid.NewGuid();

        RouteCode = routeCode;
        SourceLocation = sourceLocation;
        DestinationLocation = destinationLocation;
        DistanceKm = distanceKm;

        SetCreated(createdBy);
    }

    public void Update(
        string sourceLocation,
        string destinationLocation,
        decimal distanceKm,
        string? updatedBy = "System")
    {
        SourceLocation = sourceLocation;
        DestinationLocation = destinationLocation;
        DistanceKm = distanceKm;

        SetUpdated(updatedBy);
    }

    public void MarkAsDeleted(
        string? updatedBy = "System")
    {
        SoftDelete(updatedBy);
    }
}