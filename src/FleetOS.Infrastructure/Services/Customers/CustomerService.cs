using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Customers.DTOs;
using FleetOS.Application.Features.Customers.Interfaces;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Customers;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Customers;

public class CustomerService : ICustomerService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public CustomerService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _context.Customers
                .AnyAsync(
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
            CustomerFactory.Create(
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

        await _context.Customers
            .AddAsync(
                customer,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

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
        var query =
            _context.Customers
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var customers =
            await query
                .OrderBy(
                    x => x.CustomerCode)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<CustomerDto>>(
                customers);

        var result =
            new PagedResult<CustomerDto>
            {
                Items = items,
                PageNumber =
                    request.PageNumber,

                PageSize =
                    request.PageSize,

                TotalRecords =
                    totalRecords
            };

        return Result<
            PagedResult<CustomerDto>>
            .Ok(result);
    }

    public async Task<Result<CustomerDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var customer =
            await _context.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (customer is null)
        {
            return Result<CustomerDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Customer));
        }

        var dto =
            _mapper.Map<CustomerDto>(
                customer);

        return Result<CustomerDto>
            .Ok(dto);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer =
            await _context.Customers
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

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

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Customer));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var customer =
            await _context.Customers
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (customer is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Customer));
        }

        customer.SoftDelete();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Customer));
    }
}