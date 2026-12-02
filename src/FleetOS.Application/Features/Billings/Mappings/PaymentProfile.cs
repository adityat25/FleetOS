using AutoMapper;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Features.Billings.Mappings;

public sealed class PaymentProfile
    : Profile
{
    public PaymentProfile()
    {
        CreateMap<
            Payment,
            PaymentDto>()
            .ForMember(
                d => d.CustomerName,
                opt => opt.MapFrom(
                    s => s.Customer.CustomerName))
            .ForMember(d => d.PaymentDate,
                opt => opt.MapFrom(s => s.PaymentDate.ToDateTime(TimeOnly.MinValue)))
            .ForMember(
                d => d.AllocatedAmount,
                opt => opt.MapFrom(
                    s => s.AllocatedAmount))
            .ForMember(
                d => d.UnallocatedAmount,
                opt => opt.MapFrom(
                    s => s.UnallocatedAmount));

        CreateMap<
            Payment,
            PaymentDetailDto>()
            .IncludeBase<
                Payment,
                PaymentDto>();
    }
}
