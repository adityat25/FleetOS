namespace FleetOS.Application.Features.Shared.DTOs;

public class RouteRequestBase
{
    public string SourceLocation { get; set; }
        = string.Empty;

    public string DestinationLocation { get; set; }
        = string.Empty;

    public decimal DistanceKm { get; set; }
}
public sealed class CreateRouteRequest
    : RouteRequestBase
{
    public string RouteCode { get; set; }
        = string.Empty;
}
public sealed class UpdateRouteRequest
    : RouteRequestBase
{
}
