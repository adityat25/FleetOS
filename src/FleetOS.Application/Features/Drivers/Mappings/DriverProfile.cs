using AutoMapper;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Application.Features.Drivers.Mappings;

public class DriverProfile : Profile
{
    public DriverProfile()
    {
        CreateMap<
            Driver,
            DriverDto>();

        CreateMap<
            DriverDocument,
            DriverDocumentDto>()
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName))
            .ForMember(d => d.DocumentFilePath, opt => opt.MapFrom(s => s.DocumentPath))
            .ForMember(
                d => d.IsExpired,
                opt => opt.MapFrom(
                    s => s.IsExpired()))
            .ForMember(
                d => d.RemainingDays,
                opt => opt.MapFrom(
                    s => s.RemainingDays()));
    }
}
