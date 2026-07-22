using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Trucks.DTOs;

public sealed class TruckOdometerDetailDto
: TruckOdometerDto
{
    public DateTime CreatedOn
    {
        get;
        set;
    }

    public string? CreatedBy
    {
        get;
        set;
    }

    public DateTime? ModifiedOn
    {
        get;
        set;
    }

    public string? ModifiedBy
    {
        get;
        set;
    }
}
