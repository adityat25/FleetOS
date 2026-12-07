namespace FleetOS.Application.Features.Shared.DTOs;

public class RouteDto
{
    public Guid Id { get; set; }
    public bool IsActive { get; set; }

    public string RouteCode { get; set; }
        = string.Empty;

    public string SourceLocation { get; set; }
        = string.Empty;

    public string DestinationLocation { get; set; }
        = string.Empty;

    public decimal DistanceKm { get; set; }
}