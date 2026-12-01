using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Customers.DTOs;
using FleetOS.Application.Features.Customers.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Customers;

namespace FleetOS.Infrastructure.Services.Customers;

public class CustomerService : ICustomerService
{
    private readonly IRepository<Customer> _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CustomerService(
        IRepository<Customer> customers,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _customers.ExistsAsync(
                    x =>
                        x.CustomerCode ==
                        request.CustomerCode,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.Customer));
        }

        var customer =
            new Customer(
                request.CustomerCode,
                request.CustomerName,
                request.CustomerType);

        customer.Update(
            request.CustomerName,
            request.ContactPerson,
            request.PhoneNumber,
            request.Email,
            request.GSTNumber,
            request.PANNumber,
            request.Address,
            request.City,
            request.State,
            request.Pincode,
            request.PaymentTermsInDays,
            request.CreditLimit,
            request.Notes);

        await _customers.AddAsync(customer, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Ok(
            customer.Id,
            MessageHelper.Created(
                EntityNames.Customer));
    }

    public async Task<Result<PagedResult<CustomerDto>>>
        GetAllAsync(
            PagedRequest request,
            CancellationToken cancellationToken)
    {
        var page = await _customers.GetPageAsync(request, x => x.CustomerCode, cancellationToken);

        var items =
            _mapper.Map<
                List<CustomerDto>>(
                page.Items);

        var result =
            new PagedResult<CustomerDto>
            {
                Items = items,
                PageNumber =
                    request.PageNumber,

                PageSize =
                    request.PageSize,

                TotalRecords =
                    page.TotalRecords
            };

        return Result<
            PagedResult<CustomerDto>>
            .Ok(result);
    }

    public async Task<Result<CustomerDetailDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var customer =
            await _customers.GetReadOnlyByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return Result<CustomerDetailDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Customer));
        }

        var dto =
            _mapper.Map<CustomerDetailDto>(
                customer);

        return Result<CustomerDetailDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer =
            await _customers.GetByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Customer));
        }

        customer.Update(
            request.CustomerName,
            request.ContactPerson,
            request.PhoneNumber,
            request.Email,
            request.GSTNumber,
            request.PANNumber,
            request.Address,
            request.City,
            request.State,
            request.Pincode,
            request.PaymentTermsInDays,
            request.CreditLimit,
            request.Notes);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Customer));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer =
            await _customers.GetByIdAsync(id, cancellationToken);

        if (customer is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Customer));
        }

        customer.SoftDelete();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Customer));
    }
}
