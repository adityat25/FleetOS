using AutoMapper;
using FleetOS.Application.Features.Trips.DTOs;
using FleetOS.Domain.Entities.Trips;

namespace FleetOS.Application.Features.Trips.Mappings;

public sealed class TripProfile : Profile
{
    public TripProfile()
    {
        CreateMap<Trip, TripDto>()
            .ForMember(
                d => d.CustomerName,
                opt => opt.MapFrom(
                    s => s.Customer.CustomerName))
            .ForMember(
                d => d.VehicleNumber,
                opt => opt.MapFrom(
                    s => s.Vehicle.VehicleNumber))
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName));

        CreateMap<Trip, TripDetailDto>()
            .ForMember(dto => dto.Crew, options => options.Ignore())
            .ForMember(dto => dto.VehicleUsesFuel, options => options.MapFrom(trip => trip.Vehicle.UsesFuel))
            .ForMember(
                d => d.CustomerName,
                opt => opt.MapFrom(
                    s => s.Customer.CustomerName))
            .ForMember(
                d => d.VehicleNumber,
                opt => opt.MapFrom(
                    s => s.Vehicle.VehicleNumber))
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName))
            .ForMember(
                d => d.RouteCode,
                opt => opt.MapFrom(
                    s => s.Route != null
                    ? s.Route.RouteCode
                    : null))
            .ForMember(
                d => d.StatusHistories,
                opt => opt.MapFrom(
                    s => s.StatusHistories));

        CreateMap<TripVehicleAttachment, TripVehicleAttachmentDto>();

        CreateMap<
            TripStatusHistory,
            TripStatusHistoryDto>();

        CreateMap<
            TripExpense,
            TripExpenseDto>()
            .ForMember(
                d => d.TripNumber,
                opt => opt.MapFrom(
                    s => s.Trip.TripNumber));

        CreateMap<
            FuelEntry,
            FuelEntryDto>()
            .ForMember(
                d => d.TripNumber,
                opt => opt.MapFrom(
                    s => s.Trip.TripNumber))
            .ForMember(
                d => d.VehicleNumber,
                opt => opt.MapFrom(
                    s => s.Vehicle.VehicleNumber))
            .ForMember(
                d => d.DriverName,
                opt => opt.MapFrom(
                    s => s.Driver.DriverName));
    }
}
