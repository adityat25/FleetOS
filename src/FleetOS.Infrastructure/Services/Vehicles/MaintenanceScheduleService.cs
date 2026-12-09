using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using FleetOS.Application.Features.Vehicles.DTOs;
using FleetOS.Application.Features.Vehicles.Interfaces;
using FleetOS.Application.Models;
using FleetOS.Domain.Entities.Analytics;
using FleetOS.Domain.Entities.Vehicles;
using FleetOS.Domain.Enums;
using FleetOS.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FleetOS.Infrastructure.Services.Vehicles;

internal sealed class MaintenanceScheduleService(FleetDbContext db, FleetCalendar calendar) : IMaintenanceScheduleService
{
    public Task<List<VehicleTypeLookup>> GetTypesAsync(int? includeId, CancellationToken ct) =>
        db.VehicleTypes.AsNoTracking().Where(type => type.IsActive || type.Id == includeId)
            .OrderBy(type => type.Name)
            .Select(type => new VehicleTypeLookup(type.Id, type.Code, type.Name, type.IsActive)).ToListAsync(ct);

    public async Task<List<MaintenanceTemplateDto>> GetTemplatesAsync(CancellationToken ct) =>
        (await Templates().OrderBy(x => x.Manufacturer).ThenBy(x => x.Model).ThenByDescending(x => x.Version)
            .ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<Result<Guid>> SaveDraftAsync(Guid? id, MaintenanceTemplateInput input, string actor, CancellationToken ct)
    {
        if (input.ModelYearFrom > input.ModelYearTo ||
            input.Items.Any(x => !ValidInterval(x.ServiceType, x.IntervalKm, x.IntervalMonths)) ||
            input.Items.Select(x => x.ServiceType).Distinct().Count() != input.Items.Count)
            return Result<Guid>.Failure("Use a valid year range and one positive interval per service.");

        if (!await db.VehicleTypes.AnyAsync(x => x.Id == input.VehicleTypeId && x.IsActive, ct))
            return Result<Guid>.Failure("Choose an active vehicle type.");

        var template = id.HasValue
            ? await db.VehicleMaintenanceTemplates.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct)
            : new VehicleMaintenanceTemplate(actor);
        if (template is null || (id.HasValue && (template.Revision != input.Revision || template.PublishedAt.HasValue)))
            return Result<Guid>.Failure("The template changed or was published. Reload it and try again.");

        var manufacturer = input.Manufacturer.Trim();
        var model = input.Model.Trim();
        var variant = Normalize(input.EngineVariant);
        var profile = Normalize(input.OperatingProfile);
        var key = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            input.VehicleTypeId,
            Manufacturer = manufacturer.ToUpperInvariant(),
            Model = model.ToUpperInvariant(),
            Variant = variant?.ToUpperInvariant(),
            input.ModelYearFrom,
            input.ModelYearTo,
            Profile = profile?.ToUpperInvariant()
        })));
        var version = template.ApplicabilityKey == key ? template.Version :
            1 + (await db.VehicleMaintenanceTemplates.IgnoreQueryFilters().Where(x => x.ApplicabilityKey == key)
                .MaxAsync(x => (int?)x.Version, ct) ?? 0);

        template.SetDraft(input.VehicleTypeId, manufacturer, model, variant, input.ModelYearFrom, input.ModelYearTo,
            profile, Normalize(input.SourceReference), key, version, actor);
        var types = input.Items.Select(x => x.ServiceType).ToHashSet();
        foreach (var item in template.Items.Where(x => !types.Contains(x.ServiceType)).ToList())
            template.Items.Remove(item);
        foreach (var row in input.Items)
        {
            var item = template.Items.SingleOrDefault(x => x.ServiceType == row.ServiceType);
            if (item is null)
                template.Items.Add(new(template.Id, row.ServiceType, row.IntervalKm, row.IntervalMonths));
            else
                item.SetIntervals(row.IntervalKm, row.IntervalMonths);
        }

        if (!id.HasValue)
            db.VehicleMaintenanceTemplates.Add(template);
        try
        {
            await db.SaveChangesAsync(ct);
            return Result<Guid>.Ok(template.Id, "Template draft saved.");
        }
        catch (DbUpdateException error) when (IsWriteConflict(error))
        {
            return Result<Guid>.Failure("A template changed while saving. Reload and try again.");
        }
    }

    public async Task<Result> ChangePublicationAsync(Guid id, Guid revision, bool publish, string actor, CancellationToken ct)
    {
        var template = await db.VehicleMaintenanceTemplates.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (template is null || template.Revision != revision)
            return Result.Failure("The template changed. Reload it and try again.");
        if (publish)
        {
            if (template.PublishedAt.HasValue || template.Items.Count == 0 || template.SourceReference is null)
                return Result.Failure("A draft requires a source reference and at least one service before publication.");
            template.Publish(actor);
        }
        else
        {
            if (!template.PublishedAt.HasValue)
                return Result.Failure("Only published templates can be deactivated.");
            template.Retire(actor);
        }
        return await SaveConfigurationAsync(publish ? "Template published." : "Template deactivated.", ct);
    }

    public async Task<MaintenanceConfigurationDto?> GetConfigurationAsync(Guid id, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (vehicle is null)
            return null;

        var candidates = await Templates().Where(x => x.Id == vehicle.MaintenanceTemplateId ||
            (x.PublishedAt.HasValue && x.IsActive && x.VehicleTypeId == vehicle.VehicleTypeId)).ToListAsync(ct);
        var matching = candidates.Where(x => x.IsActive && x.PublishedAt.HasValue && Matches(x, vehicle))
            .OrderBy(x => x.EngineVariant is null).ThenBy(x => x.OperatingProfile is null)
            .ThenByDescending(x => x.Version).ThenBy(x => x.Id).Select(ToDto).ToList();
        var custom = await db.VehicleMaintenanceOverrides.AsNoTracking().Where(x => x.VehicleId == id)
            .OrderBy(x => x.ServiceType)
            .Select(x => new MaintenanceOverrideInput(x.ServiceType, x.IntervalKm, x.IntervalMonths, x.Reason))
            .ToListAsync(ct);
        var assigned = candidates.SingleOrDefault(x => x.Id == vehicle.MaintenanceTemplateId);
        return new(id, vehicle.MaintenanceConfigurationRevision, vehicle.EngineVariant, vehicle.OperatingProfile,
            assigned is null ? null : ToDto(assigned), matching, custom);
    }

    public async Task<Result> AssignAsync(Guid id, MaintenanceAssignmentInput input, string actor, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (vehicle is null || vehicle.MaintenanceConfigurationRevision != input.Revision)
            return Result.Failure("The vehicle or its maintenance configuration changed. Reload and try again.");
        if (input.TemplateId is { } templateId && templateId != vehicle.MaintenanceTemplateId)
        {
            var template = await db.VehicleMaintenanceTemplates.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == templateId && x.IsActive && x.PublishedAt.HasValue, ct);
            if (template is null || !Matches(template, vehicle))
                return Result.Failure("Choose a published, active template that matches this vehicle.");
        }
        vehicle.ConfigureMaintenance(input.TemplateId, vehicle.EngineVariant, vehicle.OperatingProfile, actor);
        var result = await SaveConfigurationAsync("Maintenance template assignment saved.", ct);
        if (result.Success)
            await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<Result> SetOverrideAsync(Guid id, ServiceTypeEnum service, MaintenanceOverrideUpdate input,
        string actor, CancellationToken ct)
    {
        if (!Enum.IsDefined(service) ||
            ((input.IntervalKm.HasValue || input.IntervalMonths.HasValue) &&
                (!ValidInterval(service, input.IntervalKm, input.IntervalMonths) || string.IsNullOrWhiteSpace(input.Reason))))
            return Result.Failure("Provide a positive interval and a reason for the override.");

        var vehicle = await db.Vehicles.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (vehicle is null || vehicle.MaintenanceConfigurationRevision != input.Revision)
            return Result.Failure("The vehicle or its maintenance configuration changed. Reload and try again.");

        var custom = await db.VehicleMaintenanceOverrides.SingleOrDefaultAsync(x => x.VehicleId == id && x.ServiceType == service, ct);
        if (input.IntervalKm is null && input.IntervalMonths is null)
        {
            if (custom is null)
                return Result.Ok("The service already inherits its template intervals.");
            custom.SoftDelete(actor);
        }
        else
        {
            if (custom is null)
            {
                custom = new(id, service, actor);
                db.VehicleMaintenanceOverrides.Add(custom);
            }
            custom.SetIntervals(input.IntervalKm, input.IntervalMonths, input.Reason!.Trim(), actor);
        }

        vehicle.ConfigureMaintenance(vehicle.MaintenanceTemplateId, vehicle.EngineVariant, vehicle.OperatingProfile, actor);
        return await SaveConfigurationAsync("Service interval override saved.", ct);
    }

    public async Task<List<ServicePredictionDto>> GetOverviewAsync(int take, bool currentOnly, CancellationToken ct)
    {
        var today = calendar.Today;
        var rows = db.VehicleServicePredictions.AsNoTracking().Where(x => x.Vehicle.IsActive &&
            x.Vehicle.VehicleStatus != VehicleStatusEnum.Inactive && x.Vehicle.VehicleStatus != VehicleStatusEnum.Sold);
        if (currentOnly)
            rows = rows.Where(x => x.InputVersion == x.Vehicle.MaintenanceInputVersion &&
                (x.TargetOdometerKm != null || x.ScheduledDate != null));

        // A vehicle has at most one row for each service type. This bound allows
        // selecting the best row per vehicle without loading the full fleet.
        var serviceCount = Enum.GetValues<ServiceTypeEnum>().Length;
        var ordered = await Project(Order(rows, today).Take(take * serviceCount), today).ToListAsync(ct);
        return ordered.DistinctBy(x => x.VehicleId).Take(take).ToList();
    }

    public async Task<VehicleMaintenanceStatusDto?> GetStatusAsync(Guid id, CancellationToken ct)
    {
        var vehicle = await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (vehicle is null)
            return null;

        var today = calendar.Today;
        var rows = await Project(Order(db.VehicleServicePredictions.AsNoTracking().Where(x => x.VehicleId == id), today),
            today).ToListAsync(ct);
        var status = vehicle.MaintenanceCalculatedVersion != vehicle.MaintenanceInputVersion || rows.Any(x => x.Status == "Stale")
            ? "Stale" : rows.Count == 0 ? "No schedule" : "Calculated";
        return new(id, vehicle.VehicleNumber, vehicle.RegistrationNumber, status, rows);
    }

    public Task<List<Guid>> ResolveExactVehicleAsync(string reference, CancellationToken ct)
    {
        var value = reference.Trim();
        return db.Vehicles.AsNoTracking().Where(x => x.VehicleNumber == value || x.RegistrationNumber == value)
            .OrderBy(x => x.Id).Select(x => x.Id).Take(2).ToListAsync(ct);
    }

    public async Task RefreshAsync(bool pendingOnly, CancellationToken ct)
    {
        var vehicles = db.Vehicles.AsNoTracking().Where(x => x.IsActive &&
            x.VehicleStatus != VehicleStatusEnum.Inactive && x.VehicleStatus != VehicleStatusEnum.Sold);
        if (pendingOnly)
            vehicles = vehicles.Where(x => x.MaintenanceCalculatedVersion != x.MaintenanceInputVersion);
        var ids = await vehicles.OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        foreach (var id in ids)
            await RefreshVehicleAsync(id, pendingOnly, ct);
    }

    private async Task RefreshVehicleAsync(Guid id, bool pendingOnly, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var vehicle = await db.Vehicles.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (vehicle is null || (pendingOnly && vehicle.MaintenanceCalculatedVersion == vehicle.MaintenanceInputVersion))
            return;

        var capture = DateTime.UtcNow;
        var services = await db.ServiceHistories.AsNoTracking().Include(x => x.VehicleOdometerHistory)
            .Where(x => x.VehicleId == id && x.ServiceDate <= capture)
            .OrderByDescending(x => x.ServiceDate).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync(ct);
        var readings = await db.VehicleOdometerHistories.AsNoTracking()
            .Where(x => x.VehicleId == id && x.OdometerReading > 0 && x.ReadingDate <= capture)
            .OrderByDescending(x => x.ReadingDate).ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync(ct);
        var items = await db.VehicleMaintenanceTemplateItems.AsNoTracking().Where(x => x.TemplateId == vehicle.MaintenanceTemplateId)
            .ToListAsync(ct);
        var custom = await db.VehicleMaintenanceOverrides.AsNoTracking().Where(x => x.VehicleId == id).ToListAsync(ct);
        var rows = await db.VehicleServicePredictions.Where(x => x.VehicleId == id).ToDictionaryAsync(x => x.ServiceType, ct);
        foreach (var row in VehicleServiceCalculation.Calculate(vehicle, services, readings, items, custom, capture, calendar))
        {
            if (rows.Remove(row.ServiceType, out var previous))
                db.Entry(previous).CurrentValues.SetValues(row);
            else
                db.VehicleServicePredictions.Add(row);
        }

        db.VehicleServicePredictions.RemoveRange(rows.Values);
        vehicle.MarkMaintenanceCalculated(calendar.LocalDate(capture));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        db.ChangeTracker.Clear();
    }

    private static IOrderedQueryable<VehicleServicePrediction> Order(IQueryable<VehicleServicePrediction> rows, DateOnly today) =>
        rows.OrderBy(x => x.InputVersion != x.Vehicle.MaintenanceInputVersion)
            .ThenBy(x => x.RemainingKm != 0 && (x.ScheduledDate == null || x.ScheduledDate > today))
            .ThenBy(x => x.ScheduledDate == null && x.ProjectedMileageDate == null)
            .ThenBy(x => x.ScheduledDate == null || (x.ProjectedMileageDate != null && x.ProjectedMileageDate < x.ScheduledDate)
                ? x.ProjectedMileageDate : x.ScheduledDate)
            .ThenBy(x => x.RemainingKm == null).ThenBy(x => x.RemainingKm)
            .ThenBy(x => x.Vehicle.VehicleNumber).ThenBy(x => x.ServiceType).ThenBy(x => x.VehicleId);

    private static IQueryable<ServicePredictionDto> Project(IQueryable<VehicleServicePrediction> rows, DateOnly today) =>
        rows.Select(x => new ServicePredictionDto(x.VehicleId, x.Vehicle.VehicleNumber, x.Vehicle.RegistrationNumber,
            x.ServiceType, x.TargetOdometerKm, x.ScheduledDate, x.ProjectedMileageDate, x.RemainingKm,
            x.InputVersion != x.Vehicle.MaintenanceInputVersion ? "Stale" :
                x.ScheduledDate < today ? "Overdue" : x.ScheduledDate == today || x.RemainingKm == 0 ? "Due" :
                x.IsIncomplete ? "Missing data" : "Upcoming",
            x.OdometerSource, x.DateSource, x.Reason, x.ServiceHistoryId, x.TemplateId, x.OverrideId, DateTime.SpecifyKind(x.CalculatedAt, DateTimeKind.Utc)));

    private async Task<Result> SaveConfigurationAsync(string message, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Ok(message);
        }
        catch (DbUpdateException error) when (IsWriteConflict(error))
        {
            return Result.Failure("The maintenance configuration changed. Reload it and try again.");
        }
    }

    private IQueryable<VehicleMaintenanceTemplate> Templates() => db.VehicleMaintenanceTemplates.AsNoTracking().Include(x => x.Items);
    private static bool Matches(VehicleMaintenanceTemplate template, Vehicle vehicle) =>
        template.Matches(vehicle.VehicleTypeId, vehicle.Manufacturer, vehicle.Model, vehicle.ManufacturingYear,
            vehicle.EngineVariant, vehicle.OperatingProfile);
    private static bool IsWriteConflict(DbUpdateException error) =>
        error is DbUpdateConcurrencyException || error.InnerException is SqlException { Number: 2601 or 2627 or 1205 };
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool ValidInterval(ServiceTypeEnum type, int? km, int? months) =>
        Enum.IsDefined(type) && km is not <= 0 && months is not <= 0 && (km.HasValue || months.HasValue);

    private static MaintenanceTemplateDto ToDto(VehicleMaintenanceTemplate x) =>
        new(x.Id, x.VehicleTypeId, x.Manufacturer, x.Model, x.EngineVariant, x.ModelYearFrom, x.ModelYearTo,
            x.OperatingProfile, x.SourceReference, x.Version, x.Revision,
            x.PublishedAt.HasValue ? DateTime.SpecifyKind(x.PublishedAt.Value, DateTimeKind.Utc) : null,
            x.IsActive, x.Items.OrderBy(i => i.ServiceType)
                .Select(i => new MaintenanceInterval(i.ServiceType, i.IntervalKm, i.IntervalMonths)).ToList());
}
