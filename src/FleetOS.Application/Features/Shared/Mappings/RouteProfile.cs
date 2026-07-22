using AutoMapper;
using FleetOS.Application.Features.Shared.DTOs;
using FleetOS.Domain.Entities.Shared;

namespace FleetOS.Application.Features.Shared.Mappings;

public class RouteProfile : Profile
{
    public RouteProfile()
    {
        CreateMap<Route, RouteDto>();
    }
}