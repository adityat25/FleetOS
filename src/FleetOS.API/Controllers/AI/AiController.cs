using FleetOS.Application.Authentication;
using Microsoft.AspNetCore.Authorization;
using FleetOS.AI.Interfaces;
using FleetOS.API.Common;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.AI;

[Authorize(Policy = FleetPermissions.Copilot)]
public class AIController : BaseController
{
    private readonly IChatService _chatService;

    public AIController(
        IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Chat with FleetOS AI.
    /// </summary>
    [HttpPost("chat")]
    public async Task<IActionResult> Chat(
     [FromBody] string request,
     CancellationToken cancellationToken)
    {
        var response =
            await _chatService.AskAsync(
                request,
                cancellationToken);

        return Ok(response);
    }
}
