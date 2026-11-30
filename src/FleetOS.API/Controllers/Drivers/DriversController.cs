using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.API.Common;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Drivers.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.Drivers
{

    [Authorize(Policy = FleetPermissions.OperationsRead)]
    public class DriversController : BaseController
    {
        private readonly IDriverService _driverService;

        public DriversController(
            IDriverService driverService)
        {
            _driverService = driverService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
        [FromQuery] PagedRequest request,
        CancellationToken cancellationToken)
        {
            return HandleResponse(
                await _driverService.GetAllAsync(
                    request,
                    cancellationToken));
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            return HandleResponse(
                await _driverService.GetByIdAsync(
                    id,
                    cancellationToken));
        }

        [Authorize(Policy = FleetPermissions.OperationsWrite)]
        [HttpPost]
        public async Task<IActionResult> Create(
            CreateDriverRequest request,
            CancellationToken cancellationToken)
        {
            var response =
                await _driverService.CreateAsync(
                    request,
                    cancellationToken);

            if (!response.Success)
                return HandleResponse(response);

            return CreatedAtAction(
                nameof(GetById),
                new { id = response.Data },
                response);
        }

        [Authorize(Policy = FleetPermissions.OperationsWrite)]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(
            Guid id,
            UpdateDriverRequest request,
            CancellationToken cancellationToken)
        {
            return HandleResponse(
                await _driverService.UpdateAsync(
                    id,
                    request,
                    cancellationToken));
        }

        [Authorize(Policy = FleetPermissions.OperationsWrite)]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(
            Guid id,
            CancellationToken cancellationToken)
        {
            return HandleResponse(
                await _driverService.DeleteAsync(
                    id,
                    cancellationToken));
        }
    }
}
