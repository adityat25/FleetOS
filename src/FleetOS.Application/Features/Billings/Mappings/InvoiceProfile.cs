using AutoMapper;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Features.Billings.Mappings;

public sealed class InvoiceProfile
    : Profile
{
    public InvoiceProfile()
    {
        CreateMap<Invoice, InvoiceDto>()
            .ForMember(
                d => d.CustomerName,
                opt => opt.MapFrom(
                    s => s.Customer.CustomerName))
            .ForMember(
                d => d.TripNumber,
                opt => opt.MapFrom(
                    s => s.Trip.TripNumber));

        CreateMap<Invoice, InvoiceDetailDto>()
            .IncludeBase<
                Invoice,
                InvoiceDto>();
    }
}