using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Domain.Factories.Drivers;
using FleetOS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Drivers;

public class DriverService : IDriverService
{
    private readonly FleetDbContext _context;
    private readonly IMapper _mapper;

    public DriverService(
        FleetDbContext context,
        IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateDriverRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _context.Drivers
                .AnyAsync(
                    x =>
                        x.DriverCode ==
                        request.DriverCode,
                    cancellationToken);

        if (exists)
        {
            return Result<Guid>.Failure(
                MessageHelper.AlreadyExists(
                    EntityNames.Driver));
        }

        var driver =
            DriverFactory.Create(
                request.DriverCode,
                request.DriverName,
                request.PhoneNumber,
                request.JoiningDate,
                request.Salary);

        await _context.Drivers
            .AddAsync(
                driver,
                cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result<Guid>.Ok(
            driver.Id,
            MessageHelper.Created(
                EntityNames.Driver));
    }

    public async Task<Result<PagedResult<DriverDto>>>
    GetAllAsync(
        PagedRequest request,
        CancellationToken cancellationToken)
    {
        var query =
            _context.Drivers
                .AsNoTracking();

        var totalRecords =
            await query.CountAsync(
                cancellationToken);

        var drivers =
            await query
                .OrderBy(
                    x => x.DriverCode)
                .Skip(
                    (request.PageNumber - 1)
                    * request.PageSize)
                .Take(
                    request.PageSize)
                .ToListAsync(
                    cancellationToken);

        var items =
            _mapper.Map<
                List<DriverDto>>(
                drivers);

        var result =
            new PagedResult<DriverDto>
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
            PagedResult<DriverDto>>
            .Ok(result);
    }

    public async Task<Result<DriverDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var driver =
            await _context.Drivers
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (driver is null)
        {
            return Result<DriverDto>
                .Failure(
                    MessageHelper.NotFound(
                        EntityNames.Driver));
        }

        return Result<DriverDto>
            .Ok(
                _mapper.Map<DriverDto>(
                    driver));
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        UpdateDriverRequest request,
        CancellationToken cancellationToken)
    {
        var driver =
            await _context.Drivers
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (driver is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        driver.Update(
            request.DriverName,
            request.PhoneNumber,
            request.AlternatePhoneNumber,
            request.Address,
            request.DateOfBirth,
            request.Salary,
            request.EmergencyContactName,
            request.EmergencyContactNumber);

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Driver));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var driver =
            await _context.Drivers
                .FirstOrDefaultAsync(
                    x => x.Id == id,
                    cancellationToken);

        if (driver is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        driver.MarkAsDeleted();

        await _context.SaveChangesAsync(
            cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Driver));
    }
}
