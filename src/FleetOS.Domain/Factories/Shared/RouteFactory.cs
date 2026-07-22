using FleetOS.Domain.Entities.Shared;

namespace FleetOS.Domain.Factories.Shared;

public static class RouteFactory
{
    public static Route Create(
        string routeCode,
        string sourceLocation,
        string destinationLocation,
        decimal distanceKm,
        string? createdBy = "System")
    {
        Validate(
            routeCode,
            sourceLocation,
            destinationLocation,
            distanceKm);

        return new Route(
            routeCode,
            sourceLocation,
            destinationLocation,
            distanceKm,
            createdBy);
    }

    private static void Validate(
        string routeCode,
        string sourceLocation,
        string destinationLocation,
        decimal distanceKm)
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
    }
}