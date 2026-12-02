using FleetOS.Application.Common.Pagination;

namespace FleetOS.Application.Features.VehicleOdometers.DTOs;

public sealed class VehicleOdometerQuery : PagedRequest
{
    public Guid? VehicleId { get; set; }
}
