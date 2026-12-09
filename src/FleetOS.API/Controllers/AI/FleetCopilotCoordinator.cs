using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using FleetOS.AI.DTOs;
using FleetOS.AI.Interfaces;
using FleetOS.Application.Authentication;
using FleetOS.Application.Features.Analytics.DTOs;
using FleetOS.Application.Features.Analytics.Interfaces;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Billings.DTOs;
using FleetOS.Application.Features.Billings.Interfaces;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using System.ClientModel;

namespace FleetOS.API.Controllers.AI;

public sealed partial class FleetCopilotCoordinator(
    IMaintenanceScheduleService maintenance,
    IVehicleTripComparison comparison,
    IFleetCashForecastService cashForecast,
    IInvoiceAdjustmentService adjustments,
    IAuthorizationService authorization,
    IDataProtectionProvider protection,
    IChatService chat,
    IConfiguration configuration,
    ILogger<FleetCopilotCoordinator> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ITimeLimitedDataProtector contextProtector =
        protection.CreateProtector("FleetOS.Copilot.Context.v1").ToTimeLimitedDataProtector();

    public async Task<Decision?> AnswerAsync(ClaimsPrincipal user, ChatRequestDto request, CancellationToken ct)
    {
        var question = request.Question.Trim();
        var subject = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var context = ReadContext(request.ContextToken, subject);
        var recommendedMaintenance = configuration.GetValue("Fleet:UseScheduledMaintenance", false);
        var followUp = FollowUp().IsMatch(question);
        if (CashQuestion().IsMatch(question) ||
            (followUp && context?.Operations == Operation.CashForecast && !Profit().IsMatch(question) &&
                !Maintenance().IsMatch(question) && !Fuel().IsMatch(question)))
            return await ExplainCashAsync(user, subject, question, followUp ? context?.SnapshotId : null, ct);

        if (InvoiceReconciliation().IsMatch(question) ||
            (followUp && context?.Operations == Operation.BillingReconciliation &&
                !Profit().IsMatch(question) && !Fuel().IsMatch(question) && !Maintenance().IsMatch(question)))
            return await ExplainBillingAsync(user, subject, question, followUp ? context?.TripId : null, ct);
        if (AdjustmentQuestion().IsMatch(question) ||
            (followUp && context?.Operations == Operation.ApprovalStatus &&
                !Profit().IsMatch(question) && !Fuel().IsMatch(question) && !Maintenance().IsMatch(question)))
            return await ExplainAdjustmentsAsync(user, subject, question, ct);

        var asksProfit = Profit().IsMatch(question);
        var asksFuel = Fuel().IsMatch(question);
        var asksMaintenance = recommendedMaintenance && Maintenance().IsMatch(question);
        var operations = (asksProfit ? Operation.Profit : Operation.None) |
            (asksFuel ? Operation.Fuel : Operation.None) |
            (asksMaintenance ? Operation.Maintenance : Operation.None);

        if (operations == Operation.None && followUp && context is not null)
            operations = context.Operations;
        if (operations == Operation.None)
        {
            if (followUp && !string.IsNullOrWhiteSpace(request.ContextToken))
                return Reply("That lookup has expired. Ask again with a vehicle number, registration, or period.");
            return null;
        }

        if (operations.HasFlag(Operation.Maintenance) &&
            !(await authorization.AuthorizeAsync(user, FleetPermissions.MaintenancePredictions)).Succeeded)
            return new(true, null);
        var finance = operations.HasFlag(Operation.Profit) || operations.HasFlag(Operation.Fuel);
        if (finance && !(await authorization.AuthorizeAsync(user, FleetPermissions.Billing)).Succeeded)
            return new(true, null);
        if (followUp && context is not null && !await CanUseContextAsync(user, context))
            return new(true, null);

        var stopWatch = Stopwatch.StartNew();
        var nowPeriod = MonthlyPeriod().IsMatch(question) ? comparison.CurrentMonth : comparison.PreviousMonth;
        var period = followUp ? context?.Period ?? nowPeriod : nowPeriod;
        if (MonthlyPeriod().IsMatch(question) || LastMonth().IsMatch(question))
            period = nowPeriod;
        var dates = Dates().Matches(question);
        if (dates.Count > 0)
        {
            if (dates.Count != 2 ||
                !DateOnly.TryParseExact(dates[0].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from) ||
                !DateOnly.TryParseExact(dates[1].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var to) ||
                to == DateOnly.MaxValue || !comparison.IsValid(new(from, to.AddDays(1))))
                return Reply("Give a start and end date in YYYY-MM-DD format for a period of up to 366 days.");
            period = new(from, to.AddDays(1));
        }
        else if (finance && UnsupportedPeriod().IsMatch(question))
            return Reply("Give two dates in YYYY-MM-DD format, or ask for this month or last month.");

        Guid? vehicleId = null;
        var position = Position().Match(question);
        if (position.Success)
        {
            var index = PositionIndex(position);
            if (context is null || index < 0 || context.DisplayedVehicleIds.Length <= index)
                return Reply("Which vehicle do you mean? Include its fleet number or registration.");
            vehicleId = context.DisplayedVehicleIds[index];
        }
        else
        {
            var references = await ResolveReferencesAsync(question, ct);
            if (references.Ambiguous)
                return Reply("More than one vehicle matches. Give a single fleet number or registration.");
            if (references.Unmatched)
                return Reply("I couldn’t match that vehicle. Give its exact fleet number or registration.");
            vehicleId = references.VehicleId;
            if (vehicleId is null && followUp)
                vehicleId = context?.VehicleId;
        }

        VehicleTripComparisonDto? metrics = null;
        IReadOnlyList<ServicePredictionDto> schedule = [];
        VehicleMaintenanceStatusDto? detail = null;
        if (finance)
        {
            var trucks = Trucks().IsMatch(question) ? VehicleTypeEnum.Truck : (VehicleTypeEnum?)null;
            var highest = Highest().IsMatch(question);
            metrics = await comparison.ReadAsync(new(period, vehicleId, vehicleId.HasValue ? null : trucks,
                operations.HasFlag(Operation.Profit), operations.HasFlag(Operation.Fuel), highest, 5), ct);
        }

        if (operations.HasFlag(Operation.Maintenance))
        {
            if (finance && !vehicleId.HasValue)
            {
                if (metrics!.Vehicles.Count == 0)
                    return new(false, new ChatResponseDto
                    {
                        Answer = "No completed trips match that booking period.",
                        TripComparison = metrics
                    });
                if (metrics.Vehicles.Count == 1 || Ranked().IsMatch(question))
                    vehicleId = metrics.Vehicles[0].VehicleId;
                else
                    return new(false, new ChatResponseDto
                    {
                        Answer = "Which vehicle’s service schedule should I look up?",
                        TripComparison = metrics,
                        ContextToken = Protect(subject, operations, period, null, metrics.Vehicles.Select(x => x.VehicleId))
                    });
            }

            if (vehicleId is { } id)
            {
                detail = await maintenance.GetStatusAsync(id, ct);
                var serviceType = RequestedService(question);
                schedule = detail?.Services.Where(row => row.Status != "Stale" &&
                    (!serviceType.HasValue || row.ServiceType == serviceType)).ToList() ?? [];
            }
            else
                schedule = await maintenance.GetOverviewAsync(5, true, ct);
        }

        var displayed = metrics is not null
            ? metrics.Vehicles.Select(x => x.VehicleId)
            : schedule.Select(x => x.VehicleId).Distinct();
        var displayedIds = displayed.Take(5).ToArray();
        if (vehicleId.HasValue && displayedIds.Length == 0)
            displayedIds = [vehicleId.Value];

        var fallback = detail?.Status switch
        {
            "Stale" => "Maintenance inputs changed and a recalculation is pending.",
            "No schedule" => "FleetOS has no recurring intervals or workshop targets for this vehicle.",
            _ when schedule.Count == 0 && metrics is null => "FleetOS has no current maintenance results for this request.",
            _ => "FleetOS retrieved the figures below. Copilot’s explanation is temporarily unavailable."
        };
        var answer = fallback;
        var outcome = "no results";
        var hasResults = schedule.Count > 0 || metrics?.Vehicles.Count > 0;
        if (hasResults)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            try
            {
                var facts = JsonSerializer.Serialize(new
                {
                    TripComparison = metrics,
                    Maintenance = schedule,
                    IsMaintenanceShortlist = !vehicleId.HasValue && schedule.Count > 0,
                    MaintenanceStatus = detail?.Status
                }, Json);
                answer = await chat.AskAsync(question, timeout.Token, maintenanceContext: facts);
                outcome = string.IsNullOrWhiteSpace(answer) ? "empty explanation" : "explained";
                if (string.IsNullOrWhiteSpace(answer))
                    answer = fallback;
            }
            catch (Exception error) when (error is ClientResultException or HttpRequestException or TimeoutException or ChatProviderUnavailableException ||
                error is OperationCanceledException && !ct.IsCancellationRequested)
            {
                outcome = "provider unavailable";
            }
        }
        else if (metrics is not null)
            answer = "No completed trips match that booking period.";

        logger.LogInformation("Fleet Copilot lookup completed. Operations {Operations}, outcome {Outcome}, duration {DurationMs} ms",
            operations, outcome, stopWatch.ElapsedMilliseconds);
        return new(false, new ChatResponseDto
        {
            Answer = answer,
            ScheduledMaintenance = schedule,
            TripComparison = metrics,
            ContextToken = Protect(subject, operations, period, vehicleId, displayedIds),
            ExplanationStatus = outcome
        });
    }

    private async Task<Decision> ExplainBillingAsync(ClaimsPrincipal user, string? subject, string question,
        Guid? previousTrip, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(user, FleetPermissions.Billing)).Succeeded)
            return new(true, null);

        var reference = BillingReference().Match(question);
        Guid? tripId = previousTrip;
        if (reference.Success)
        {
            var matches = await adjustments.ResolveTripAsync(reference.Value, ct);
            if (matches.Count != 1)
                return Reply("Give the exact trip or invoice number for the billing reconciliation.");
            tripId = matches[0];
        }
        if (tripId is null || await adjustments.ReconcileAsync(tripId.Value, ct) is not { } data)
            return Reply("Which trip are you asking about? Include its trip number or invoice number.");

        var explanation = await ExplainFactsAsync(question, Operation.BillingReconciliation, data, ct);
        return new(false, new ChatResponseDto
        {
            Answer = explanation.Answer,
            BillingReconciliation = data,
            ExplanationStatus = explanation.Outcome,
            ContextToken = Protect(subject, Operation.BillingReconciliation, comparison.CurrentMonth, null, [], tripId: tripId)
        });
    }

    private async Task<Decision> ExplainAdjustmentsAsync(ClaimsPrincipal user, string? subject, string question, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(user, FleetPermissions.Billing)).Succeeded)
            return new(true, null);

        var state = Posted().IsMatch(question) ? "Posted" : Approved().IsMatch(question) ? "Approved" : "Pending";
        var rows = await adjustments.ListAsync(new InvoiceAdjustmentQuery { State = state, PageSize = 5 }, ct);
        var data = new CopilotAdjustmentStatus(state, rows.TotalRecords, rows.Items.ToArray());
        if (rows.TotalRecords == 0)
            return new(false, new ChatResponseDto { Answer = "No invoice adjustments match that state.", AdjustmentStatus = data });

        var explanation = await ExplainFactsAsync(question, Operation.ApprovalStatus, new
        {
            data.State, data.TotalRecords,
            Requests = data.Requests.Select(row => new { row.InvoiceNumber, row.Kind, row.Amount, row.State, row.RequestedAt })
        }, ct);
        return new(false, new ChatResponseDto
        {
            Answer = explanation.Answer,
            AdjustmentStatus = data,
            ExplanationStatus = explanation.Outcome,
            ContextToken = Protect(subject, Operation.ApprovalStatus, comparison.CurrentMonth, null, [])
        });
    }

    private async Task<(string Answer, string Outcome)> ExplainFactsAsync(string question, Operation operation, object facts,
        CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        const string fallback = "FleetOS retrieved the figures below. Copilot’s explanation is temporarily unavailable.";
        var answer = fallback;
        var outcome = "provider unavailable";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            var explanation = await chat.AskAsync(question, timeout.Token, maintenanceContext: JsonSerializer.Serialize(facts, Json));
            if (!string.IsNullOrWhiteSpace(explanation))
            {
                answer = explanation;
                outcome = "explained";
            }
        }
        catch (Exception error) when (error is ClientResultException or HttpRequestException or TimeoutException or ChatProviderUnavailableException ||
            error is OperationCanceledException && !ct.IsCancellationRequested)
        {
        }
        logger.LogInformation("Fleet Copilot lookup completed. Operations {Operations}, outcome {Outcome}, duration {DurationMs} ms",
            operation, outcome, stopwatch.ElapsedMilliseconds);
        return (answer, outcome);
    }

    private async Task<Decision> ExplainCashAsync(ClaimsPrincipal user, string? subject, string question,
        Guid? previousSnapshot, CancellationToken ct)
    {
        if (!(await authorization.AuthorizeAsync(user, FleetPermissions.Billing)).Succeeded)
            return new(true, null);

        var snapshotId = previousSnapshot ??
            (await cashForecast.ListSnapshotsAsync(ct)).FirstOrDefault()?.Id;
        if (snapshotId is null || await cashForecast.GetSnapshotAsync(snapshotId.Value, ct) is not { } snapshot)
            return Reply("There are no published cash forecast snapshots available for this request.");

        var facts = new CashForecastFacts(snapshotId.Value, snapshot.From, snapshot.Until, snapshot.AsOf,
            snapshot.Currency, snapshot.Assumptions.Scenario, snapshot.Assumptions.OpeningBalance,
            snapshot.Assumptions.CollectionDelayDays, snapshot.FinancingDue, snapshot.FinancingArrears,
            snapshot.DatedReceipts, snapshot.DatedOutflows, snapshot.UndatedReceipts, snapshot.UndatedOutflows,
            snapshot.MinimumBalance, snapshot.MinimumBalanceDate, snapshot.PeakShortfall, snapshot.Coverage);
        var explanation = await ExplainFactsAsync(question, Operation.CashForecast, facts, ct);
        return new(false, new ChatResponseDto
        {
            Answer = explanation.Answer,
            CashForecast = facts,
            ExplanationStatus = explanation.Outcome,
            ContextToken = Protect(subject, Operation.CashForecast, new(snapshot.From, snapshot.Until), null, [], snapshotId)
        });
    }

    private async Task<bool> CanUseContextAsync(ClaimsPrincipal user, ConversationContext context) =>
        (!context.Operations.HasFlag(Operation.Maintenance) ||
            (await authorization.AuthorizeAsync(user, FleetPermissions.MaintenancePredictions)).Succeeded) &&
        (!(context.Operations.HasFlag(Operation.Profit) || context.Operations.HasFlag(Operation.Fuel)) ||
            (await authorization.AuthorizeAsync(user, FleetPermissions.Billing)).Succeeded);

    private ConversationContext? ReadContext(string? token, string? subject)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4000 || subject is null)
            return null;
        try
        {
            var context = JsonSerializer.Deserialize<ConversationContext>(contextProtector.Unprotect(token), Json);
            return context?.Subject == subject ? context : null;
        }
        catch (Exception error) when (error is CryptographicException or JsonException)
        {
            return null;
        }
    }

    private string? Protect(string? subject, Operation operations, BookingPeriod period, Guid? vehicleId,
        IEnumerable<Guid> displayed, Guid? snapshotId = null, Guid? tripId = null) => subject is null ? null : contextProtector.Protect(
        JsonSerializer.Serialize(new ConversationContext(subject, operations, period, vehicleId, displayed.Take(5).ToArray(), snapshotId, tripId), Json),
        TimeSpan.FromMinutes(15));

    private async Task<(Guid? VehicleId, bool Ambiguous, bool Unmatched)> ResolveReferencesAsync(string question, CancellationToken ct)
    {
        var quoted = QuotedVehicle().Matches(question).Select(match => match.Groups["id"].Value);
        var candidates = quoted.Concat(VehicleCodes().Matches(question).Select(match => match.Value))
            .Concat(ExplicitVehicle().Matches(question).Select(match => match.Groups["id"].Value))
            .Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToArray();
        var ids = new HashSet<Guid>();
        foreach (var candidate in candidates)
            ids.UnionWith(await maintenance.ResolveExactVehicleAsync(candidate, ct));
        return (ids.Count == 1 ? ids.Single() : null, ids.Count > 1, ids.Count == 0 && candidates.Length > 0);
    }

    private static ServiceTypeEnum? RequestedService(string question) =>
        Enum.GetValues<ServiceTypeEnum>().Select(value => (ServiceTypeEnum?)value).FirstOrDefault(value =>
            Regex.IsMatch(question, Regex.Replace(value.ToString()!, "(?!^)([A-Z])", @"\s+$1"), RegexOptions.IgnoreCase));

    private static int PositionIndex(Match match)
    {
        var value = match.Groups["position"].Value.ToLowerInvariant();
        return value switch { "first" => 0, "second" => 1, "third" => 2, "fourth" => 3, "fifth" => 4,
            _ => int.TryParse(value, out var number) ? number - 1 : -1 };
    }

    private static Decision Reply(string answer) => new(false, new ChatResponseDto { Answer = answer });
    public sealed record Decision(bool Forbidden, ChatResponseDto? Response);
    private sealed record ConversationContext(string Subject, Operation Operations, BookingPeriod Period, Guid? VehicleId,
        Guid[] DisplayedVehicleIds, Guid? SnapshotId, Guid? TripId);

    [Flags]
    private enum Operation { None = 0, Profit = 1, Fuel = 2, Maintenance = 4, CashForecast = 8, BillingReconciliation = 16, ApprovalStatus = 32 }

    [GeneratedRegex(@"\b(booked vs\.? billed|billed differently|billing reconciliation|invoice variance|billed freight)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InvoiceReconciliation();
    [GeneratedRegex(@"\b(?:TRIP|INV)-[a-z0-9-]{1,80}\b", RegexOptions.IgnoreCase)]
    private static partial Regex BillingReference();
    [GeneratedRegex(@"\b(approval queue|waiting for approval|financial corrections|invoice adjustments|deduction approvals)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AdjustmentQuestion();
    [GeneratedRegex(@"\bposted\b", RegexOptions.IgnoreCase)]
    private static partial Regex Posted();
    [GeneratedRegex(@"\bapproved\b", RegexOptions.IgnoreCase)]
    private static partial Regex Approved();

    [GeneratedRegex(@"\b(cash forecast|cash flow forecast|funding shortfall|upcoming emis?|next.month (cash|emis?))\b", RegexOptions.IgnoreCase)]
    private static partial Regex CashQuestion();

    [GeneratedRegex(@"\b(profit(s|able|ability)?|margin|freight vs expenses)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Profit();
    [GeneratedRegex(@"\b(fuel cost|diesel cost|cost per (km|kilometre|kilometer)|fuel per (km|kilometre|kilometer))\b", RegexOptions.IgnoreCase)]
    private static partial Regex Fuel();
    [GeneratedRegex(@"\b(maintenance|service (due|next|schedule|thresholds?)|need(s)? (a )?servic(e|ing)|due (for service|next)|(next|upcoming) service|oil change|brake service)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Maintenance();
    [GeneratedRegex(@"\b(this|current) month\b", RegexOptions.IgnoreCase)]
    private static partial Regex MonthlyPeriod();
    [GeneratedRegex(@"\b(last|previous) month\b", RegexOptions.IgnoreCase)]
    private static partial Regex LastMonth();
    [GeneratedRegex(@"\b(yesterday|today|week|quarter|last year|this year|year to date|january|february|march|april|june|july|august|september|october|november|december)\b", RegexOptions.IgnoreCase)]
    private static partial Regex UnsupportedPeriod();
    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b")]
    private static partial Regex Dates();
    [GeneratedRegex(@"\b(what about|how about|that (one|vehicle|truck)|first|second|third|fourth|fifth)\b|#\s*[1-5]", RegexOptions.IgnoreCase)]
    private static partial Regex FollowUp();
    [GeneratedRegex(@"\b(?<position>first|second|third|fourth|fifth)\b|#\s*(?<position>[1-5])", RegexOptions.IgnoreCase)]
    private static partial Regex Position();
    [GeneratedRegex("\\x22(?<id>[^\\x22]{1,50})\\x22")]
    private static partial Regex QuotedVehicle();
    [GeneratedRegex(@"\b(?=[a-z0-9-]*[a-z])(?=[a-z0-9-]*[0-9])[a-z][a-z0-9-]{2,49}\b", RegexOptions.IgnoreCase)]
    private static partial Regex VehicleCodes();
    [GeneratedRegex(@"\b(?:vehicle number|fleet number|registration(?: number)?)\s+(?<id>[a-z0-9][a-z0-9-]{1,49})\b|\b(?<id>[A-Z]{2,}(?:-[A-Z]{2,})+)\b")]
    private static partial Regex ExplicitVehicle();
    [GeneratedRegex(@"\btrucks?\b", RegexOptions.IgnoreCase)]
    private static partial Regex Trucks();
    [GeneratedRegex(@"\b(highest|best|most|top)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Highest();
    [GeneratedRegex(@"\b(lowest|least|worst|highest|best|most|cheapest|costliest)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Ranked();
}
