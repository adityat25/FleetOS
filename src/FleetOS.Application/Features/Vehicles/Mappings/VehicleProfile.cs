using AutoMapper;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Domain.Entities.Vehicles;

namespace FleetOS.Application.Features.Vehicles.Mappings;

public class VehicleProfile : Profile
{
    public VehicleProfile()
    {
        CreateMap<CreateVehicleRequest, Vehicle>();

        CreateMap<UpdateVehicleRequest, Vehicle>();

        CreateMap<Vehicle, VehicleDto>()
            .ForMember(dto => dto.Status, options => options.MapFrom(vehicle => vehicle.VehicleStatus));

        CreateMap<Vehicle, VehicleDetailDto>()
            .ForMember(dto => dto.Status, options => options.MapFrom(vehicle => vehicle.VehicleStatus));

        CreateMap<VehicleBreakdown, VehicleBreakdownDto>()
            .ForMember(dto => dto.VehicleNumber, options => options.MapFrom(entity => entity.Vehicle.VehicleNumber))
            .ForMember(dto => dto.TripNumber, options => options.MapFrom(entity =>
                entity.Trip == null ? null : entity.Trip.TripNumber));

        CreateMap<VehicleBreakdown, VehicleBreakdownDetailDto>()
            .IncludeBase<VehicleBreakdown, VehicleBreakdownDto>();

        CreateMap<DriverAssignment, DriverAssignmentDto>()
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName))
            .ForMember(
                d => d.VehicleNumber,
                opt => opt.MapFrom(
                    s => s.Vehicle.VehicleNumber));

        CreateMap<
    VehicleDocument,
    VehicleDocumentDto>()
    .ForMember(
        d => d.VehicleNumber,
        opt => opt.MapFrom(
            s => s.Vehicle.VehicleNumber))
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
        d => d.VehicleNumber,
        opt => opt.MapFrom(
            s => s.Vehicle.VehicleNumber))
    .ForMember(
        d => d.IsServiceDue,
        opt => opt.MapFrom(
            s => s.IsServiceDue()));

        CreateMap<VehicleOdometerHistory,
          VehicleOdometerDto>()
    .ForMember(
        d => d.VehicleNumber,
        o => o.MapFrom(
            s => s.Vehicle.VehicleNumber));

        CreateMap<VehicleOdometerHistory,
                  VehicleOdometerDetailDto>()
            .IncludeBase<
                VehicleOdometerHistory,
                VehicleOdometerDto>();

        CreateMap<
    VehicleLoan,
    VehicleLoanDto>()
    .ForMember(
        d => d.VehicleNumber,
        opt => opt.MapFrom(
            s => s.Vehicle.VehicleNumber));

        CreateMap<
            EMIInstallment,
            EMIInstallmentDto>();
    }

}
