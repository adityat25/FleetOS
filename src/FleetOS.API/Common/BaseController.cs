using FleetOS.Application.Models;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Common;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseController : ControllerBase
{
    protected IActionResult HandleResponse<T>(
        Result<T> response)
    {
        if (!response.Success)
            return BadRequest(response);

        return Ok(response);
    }

    protected IActionResult HandleResponse(
        Result response)
    {
        if (!response.Success)
            return BadRequest(response);

        return Ok(response);
    }
}