using AutoMapper;
using FleetOS.Application.Features.Trucks.DTOs;
using FleetOS.Domain.Entities.Trucks;

namespace FleetOS.Application.Features.Trucks.Mappings;

public class TruckProfile : Profile
{
    public TruckProfile()
    {
        CreateMap<CreateTruckRequest, Truck>();

        CreateMap<UpdateTruckRequest, Truck>();

        CreateMap<Truck, TruckDto>()
            .ForMember(dto => dto.Status, options => options.MapFrom(truck => truck.TruckStatus));

        CreateMap<Truck, TruckDetailDto>()
            .ForMember(dto => dto.Status, options => options.MapFrom(truck => truck.TruckStatus));

        CreateMap<TruckBreakdown, TruckBreakdownDto>()
            .ForMember(dto => dto.TruckNumber, options => options.MapFrom(entity => entity.Truck.TruckNumber))
            .ForMember(dto => dto.TripNumber, options => options.MapFrom(entity =>
                entity.Trip == null ? null : entity.Trip.TripNumber));

        CreateMap<TruckBreakdown, TruckBreakdownDetailDto>()
            .IncludeBase<TruckBreakdown, TruckBreakdownDto>();

        CreateMap<DriverAssignment, DriverAssignmentDto>()
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName))
            .ForMember(
                d => d.TruckNumber,
                opt => opt.MapFrom(
                    s => s.Truck.TruckNumber));

        CreateMap<
    TruckDocument,
    TruckDocumentDto>()
    .ForMember(
        d => d.TruckNumber,
        opt => opt.MapFrom(
            s => s.Truck.TruckNumber))
    .ForMember(
        d => d.IsExpired,
        opt => opt.MapFrom(
            s => s.IsExpired()))
    .ForMember(
        d => d.RemainingDays,
        opt => opt.MapFrom(
            s => s.RemainingDays()));

        CreateMap<
    ServiceHistory,
    ServiceHistoryDto>()
    .ForMember(
        d => d.TruckNumber,
        opt => opt.MapFrom(
            s => s.Truck.TruckNumber))
    .ForMember(
        d => d.IsServiceDue,
        opt => opt.MapFrom(
            s => s.IsServiceDue()));

        CreateMap<TruckOdometerHistory,
          TruckOdometerDto>()
    .ForMember(
        d => d.TruckNumber,
        o => o.MapFrom(
            s => s.Truck.TruckNumber));

        CreateMap<TruckOdometerHistory,
                  TruckOdometerDetailDto>()
            .IncludeBase<
                TruckOdometerHistory,
                TruckOdometerDto>();

        CreateMap<
    TruckLoan,
    TruckLoanDto>()
    .ForMember(
        d => d.TruckNumber,
        opt => opt.MapFrom(
            s => s.Truck.TruckNumber));

        CreateMap<
            EMIInstallment,
            EMIInstallmentDto>();
    }

}
