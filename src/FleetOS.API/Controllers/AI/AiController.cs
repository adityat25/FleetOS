using System.Text.Json;
using System.Text.RegularExpressions;
using FleetOS.AI.DTOs;
using FleetOS.AI.Interfaces;
using FleetOS.API.Common;
using FleetOS.Application.Authentication;
using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Dashboard.DTOs;
using FleetOS.Application.Features.Dashboard.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOS.API.Controllers.AI;

[Authorize(Policy = FleetPermissions.Copilot)]
public sealed partial class AIController(
    IChatService chat,
    IDashboardService dashboard,
    IAuthorizationService authorization,
    FleetCopilotCoordinator coordinator) : BaseController
{
    private static readonly JsonSerializerOptions ContextJson = new(JsonSerializerDefaults.Web);

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] string request, CancellationToken cancellationToken)
    {
        var response = await AnswerAsync(new ChatRequestDto { Question = request }, cancellationToken);
        return response.Value is { } value ? Ok(value.Answer) : response.Result!;
    }

    [HttpPost("conversation")]
    public Task<ActionResult<ChatResponseDto>> Conversation(
        ChatRequestDto request, CancellationToken cancellationToken) =>
        AnswerAsync(request, cancellationToken);

    private async Task<ActionResult<ChatResponseDto>> AnswerAsync(
        ChatRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest(new { message = "Enter a question." });

        if (request.Question.Length > 2000)
            return BadRequest(new { message = "Questions must be 2,000 characters or fewer." });

        if (await coordinator.AnswerAsync(User, request, cancellationToken) is { } decision)
            return decision.Forbidden ? Forbid() : decision.Response!;

        var question = request.Question.Trim();
        var recentQuestions = (request.RecentQuestions ?? [])
            .Where(previous => !string.IsNullOrWhiteSpace(previous))
            .TakeLast(4)
            .Select(previous => previous.Trim())
            .Select(previous => previous[..Math.Min(previous.Length, 1_000)])
            .ToArray();
        var asksAboutMaintenance = IsFleetMaintenanceQuestion(question) ||
            (MaintenanceFollowUp().IsMatch(question) && recentQuestions.Any(IsFleetMaintenanceQuestion));

        DashboardMaintenancePredictionDto[] predictions = [];
        string? maintenanceContext = null;
        if (asksAboutMaintenance)
        {
            if (!(await authorization.AuthorizeAsync(User, FleetPermissions.MaintenancePredictions)).Succeeded)
                return Forbid();

            var result = await dashboard.GetMaintenancePredictionsAsync(
                new PagedRequest { PageSize = 5 }, cancellationToken);
            if (!result.Success || result.Data is not { } page)
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "Maintenance estimates are unavailable." });

            predictions = page.Items.Where(row => !row.IsStale && row.RiskScore.HasValue).ToArray();
            if (predictions.Length == 0)
                return new ChatResponseDto { Answer = "FleetOS has no current maintenance estimates to share." };

            // Only send the dashboard fields needed to answer the question.
            maintenanceContext = JsonSerializer.Serialize(predictions.Select((row, index) => new
            {
                Position = index + 1,
                row.VehicleNumber,
                row.PredictionReason,
                row.PredictedServiceDate,
                row.EstimatedRemainingKm,
                row.RiskScore,
                row.OdometerReadingDate,
                row.GeneratedAt
            }), ContextJson);
        }

        try
        {
            var answer = await chat.AskAsync(question, cancellationToken, recentQuestions, maintenanceContext);
            return new ChatResponseDto { Answer = answer, MaintenancePredictions = predictions };
        }
        catch (ChatProviderUnavailableException)
        {
            return new ChatResponseDto
            {
                Answer = "Fleet Copilot’s explanation is temporarily unavailable.",
                MaintenancePredictions = predictions,
                ExplanationStatus = "provider unavailable"
            };
        }
    }

    [GeneratedRegex(@"\b(maintenance|servic(e|ed|es|ing)|odometer|breakdowns?|risk score|due next)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MaintenanceQuestion();

    private static bool IsFleetMaintenanceQuestion(string question) =>
        MaintenanceQuestion().IsMatch(question) && FleetReference().IsMatch(question);

    [GeneratedRegex(@"\b(our|my|fleet|fleetos|vehicles|trucks|vans|predictions|estimates|due next)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FleetReference();

    [GeneratedRegex(@"\b(what about|how about|which one|that (one|vehicle)|first|second|third|fourth|fifth)\b|#\s*[1-5]", RegexOptions.IgnoreCase)]
    private static partial Regex MaintenanceFollowUp();
}
