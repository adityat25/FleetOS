using AutoMapper;
using FleetOS.Application.Features.Customers.DTOs;
using FleetOS.Domain.Entities.Customers;

namespace FleetOS.Application.Features.Customers.Mappings;

public class CustomerProfile : Profile
{
    public CustomerProfile()
    {
        CreateMap<Customer, CustomerDto>();
        CreateMap<Customer, CustomerDetailDto>();
    }
}
