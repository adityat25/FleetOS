using System.ComponentModel.DataAnnotations;
using FleetOS.Application.Common.Pagination;
using FleetOS.Domain.Enums;

namespace FleetOS.Application.Features.Vehicles.DTOs;

public sealed class VehicleQuery : PagedRequest
{
    public VehicleTypeEnum? VehicleType { get; set; }
    public bool? Towable { get; set; }
    public bool? Available { get; set; }
    public bool? UsesFuel { get; set; }

    [StringLength(100)]
    public string? Search { get; set; }
}
