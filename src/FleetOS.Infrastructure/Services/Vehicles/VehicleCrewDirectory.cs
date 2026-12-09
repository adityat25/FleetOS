using FleetOS.Application.Common.Pagination;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Infrastructure.Persistence;
using FleetOS.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services;

internal sealed class VehicleCrewDirectory(FleetDbContext db, FleetCalendar calendar) : IVehicleCrewDirectory
{
    public async Task<PagedResult<CrewMemberDto>> ListAsync(CrewMemberQuery query, bool includeCosts, CancellationToken ct)
    {
        var members = db.VehicleCrewMembers.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            members = members.Where(x => x.Name.Contains(term));
        }

        var page = await members.OrderBy(x => x.Name).ThenBy(x => x.Id).ToPageAsync(query, ct);
        var rates = new Dictionary<Guid, CrewPayRateDto>();
        if (includeCosts && page.Items.Count > 0)
        {
            var today = calendar.Today;
            var ids = page.Items.Select(x => x.Id).ToArray();
            var effective = db.VehicleCrewPayRates.AsNoTracking().Where(x => x.EffectiveFrom <= today);
            rates = await effective
                .Where(x => ids.Contains(x.CrewMemberId) && !effective.Any(later =>
                    later.CrewMemberId == x.CrewMemberId && later.EffectiveFrom > x.EffectiveFrom))
                .ToDictionaryAsync(x => x.CrewMemberId,
                    x => new CrewPayRateDto(x.Id, x.EffectiveFrom, x.PayBasis, x.Amount), ct);
        }

        return new PagedResult<CrewMemberDto>
        {
            Items = page.Items.Select(x => new CrewMemberDto(x.Id, x.Name, x.DefaultRole, rates.GetValueOrDefault(x.Id))).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalRecords = page.TotalRecords
        };
    }

    public async Task<IReadOnlyList<CrewPayRateDto>?> GetRatesAsync(Guid memberId, CancellationToken ct)
    {
        if (!await db.VehicleCrewMembers.AnyAsync(x => x.Id == memberId, ct))
            return null;

        return await db.VehicleCrewPayRates.AsNoTracking().Where(x => x.CrewMemberId == memberId)
            .OrderByDescending(x => x.EffectiveFrom)
            .Select(x => new CrewPayRateDto(x.Id, x.EffectiveFrom, x.PayBasis, x.Amount))
            .ToListAsync(ct);
    }

    public async Task<Result<Guid>> CreateAsync(CreateCrewMemberInput input, string actor, CancellationToken ct)
    {
        if (!VehicleCrewMember.IsValidProfile(input.Name, input.DefaultRole))
            return Result<Guid>.Failure("Enter a name and choose Conductor or Cleaner.");
        if (input.Rate is null || !VehicleCrewPayRate.IsValid(input.Rate.EffectiveFrom, input.Rate.PayBasis, input.Rate.Amount))
            return Result<Guid>.Failure("Enter a valid crew pay amount, basis, and effective date.");

        var member = new VehicleCrewMember(input.Name, input.DefaultRole, actor);
        db.VehicleCrewMembers.Add(member);
        db.VehicleCrewPayRates.Add(new VehicleCrewPayRate(member.Id, input.Rate.EffectiveFrom, input.Rate.PayBasis, input.Rate.Amount, actor));
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(member.Id, "Crew member added.");
    }

    public async Task<Result> UpdateAsync(Guid memberId, CrewMemberProfileInput input, string actor, CancellationToken ct)
    {
        if (!VehicleCrewMember.IsValidProfile(input.Name, input.DefaultRole))
            return Result.Failure("Enter a name and choose Conductor or Cleaner.");

        var member = await db.VehicleCrewMembers.SingleOrDefaultAsync(x => x.Id == memberId, ct);
        if (member is null)
            return Result.Failure("Crew member not found.");

        member.UpdateProfile(input.Name, input.DefaultRole, actor);
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok("Crew member updated.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure("This profile changed. Reload and try again.");
        }
    }

    public async Task<Result> AddRateAsync(Guid memberId, CrewPayRateInput input, string actor, CancellationToken ct)
    {
        if (!VehicleCrewPayRate.IsValid(input.EffectiveFrom, input.PayBasis, input.Amount))
            return Result.Failure("Enter a valid crew pay amount, basis, and effective date.");
        if (!await db.VehicleCrewMembers.AnyAsync(x => x.Id == memberId, ct))
            return Result.Failure("Crew member not found.");

        var latest = await db.VehicleCrewPayRates.Where(x => x.CrewMemberId == memberId)
            .MaxAsync(x => (DateOnly?)x.EffectiveFrom, ct);
        if (latest is { } previous && (input.EffectiveFrom <= previous || input.EffectiveFrom < calendar.Today))
            return Result.Failure("Choose today or a later date that follows the last rate's effective date.");

        db.VehicleCrewPayRates.Add(new VehicleCrewPayRate(memberId, input.EffectiveFrom, input.PayBasis, input.Amount, actor));
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok("Pay rate saved.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Result.Failure("A rate already starts on that date. Reload and try again.");
        }
    }
}
