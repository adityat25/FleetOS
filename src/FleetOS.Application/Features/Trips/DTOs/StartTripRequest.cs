using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FleetOS.Application.Features.Trips.DTOs;

public sealed class StartTripRequest
{
    public Guid?
        StartOdometerHistoryId
    {
        get;
        set;
    }

    public IReadOnlyCollection<Guid>? CrewMemberIds { get; init; }

    public DateTime ActualStartDate
    {
        get;
        set;
    }
}
