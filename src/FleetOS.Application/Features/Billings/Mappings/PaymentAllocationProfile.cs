using AutoMapper;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Domain.Entities.Billings;

namespace FleetOS.Application.Features.Billings.Mappings;

public sealed class
PaymentAllocationProfile
: Profile
{
    public PaymentAllocationProfile()
    {
        CreateMap<
            PaymentAllocation,
            PaymentAllocationDto>()
            .ForMember(
                d => d.PaymentNumber,
                opt => opt.MapFrom(
                    s => s.Payment.PaymentNumber))
            .ForMember(
                d => d.InvoiceNumber,
                opt => opt.MapFrom(
                    s => s.Invoice.InvoiceNumber));

        CreateMap<
            PaymentAllocation,
            PaymentAllocationDetailDto>()
            .IncludeBase<
                PaymentAllocation,
                PaymentAllocationDto>();
    }
}
