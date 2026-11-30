using AutoMapper;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Constants;
using FleetOS.Application.Features.Drivers.DTOs;
using FleetOS.Application.Helpers;
using FleetOS.Application.Models;
using FleetOS.Application.Repositories;
using FleetOS.Domain.Entities.Drivers;

namespace FleetOS.Infrastructure.Services.Drivers;

public class DriverService : IDriverService
{
    private readonly IRepository<Driver> _drivers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public DriverService(
        IRepository<Driver> drivers,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _drivers = drivers;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<Result<Guid>> CreateAsync(
        CreateDriverRequest request,
        CancellationToken cancellationToken)
    {
        var exists =
            await _drivers.ExistsAsync(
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
            new Driver(
                request.DriverCode,
                request.DriverName,
                request.PhoneNumber,
                request.JoiningDate,
                request.Salary);

        await _drivers.AddAsync(driver, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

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
        var page = await _drivers.GetPageAsync(request, x => x.DriverCode, cancellationToken);

        var items =
            _mapper.Map<
                List<DriverDto>>(
                page.Items);

        var result =
            new PagedResult<DriverDto>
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
            PagedResult<DriverDto>>
            .Ok(result);
    }

    public async Task<Result<DriverDto>>
        GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken)
    {
        var driver =
            await _drivers.GetReadOnlyByIdAsync(id, cancellationToken);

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
            await _drivers.GetByIdAsync(id, cancellationToken);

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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Updated(
                EntityNames.Driver));
    }

    public async Task<Result> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var driver =
            await _drivers.GetByIdAsync(id, cancellationToken);

        if (driver is null)
        {
            return Result.Failure(
                MessageHelper.NotFound(
                    EntityNames.Driver));
        }

        driver.MarkAsDeleted();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Ok(
            MessageHelper.Deleted(
                EntityNames.Driver));
    }
}
