using FleetOS.Domain.Common;
using FleetOS.Domain.Enums;

namespace FleetOS.Domain.Entities.Vehicles;

public sealed class VehicleMaintenanceTemplate : BaseEntity<Guid>
{
    public int VehicleTypeId { get; private set; }
    public string Manufacturer { get; private set; } = null!;
    public string Model { get; private set; } = null!;
    public string? EngineVariant { get; private set; }
    public int? ModelYearFrom { get; private set; }
    public int? ModelYearTo { get; private set; }
    public string? OperatingProfile { get; private set; }
    public string? SourceReference { get; private set; }
    public string ApplicabilityKey { get; private set; } = null!;
    public int Version { get; private set; }
    public Guid Revision { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public ICollection<VehicleMaintenanceTemplateItem> Items { get; } = [];

    private VehicleMaintenanceTemplate() { }

    public VehicleMaintenanceTemplate(string actor)
    {
        Id = Guid.NewGuid();
        SetCreated(actor);
    }

    public void SetDraft(int vehicleTypeId, string manufacturer, string model, string? engineVariant,
        int? modelYearFrom, int? modelYearTo, string? operatingProfile, string? sourceReference,
        string applicabilityKey, int version, string actor)
    {
        if (PublishedAt.HasValue)
            throw new InvalidOperationException("Publish a new version to change a published template.");

        VehicleTypeId = vehicleTypeId;
        Manufacturer = manufacturer;
        Model = model;
        EngineVariant = engineVariant;
        ModelYearFrom = modelYearFrom;
        ModelYearTo = modelYearTo;
        OperatingProfile = operatingProfile;
        SourceReference = sourceReference;
        ApplicabilityKey = applicabilityKey;
        Version = version;
        Touch(actor);
    }

    public bool Matches(int vehicleTypeId, string manufacturer, string model, int year,
        string? variant, string? profile) =>
        VehicleTypeId == vehicleTypeId &&
        StringComparer.OrdinalIgnoreCase.Equals(Manufacturer, manufacturer.Trim()) &&
        StringComparer.OrdinalIgnoreCase.Equals(Model, model.Trim()) &&
        (ModelYearFrom is null || year >= ModelYearFrom) &&
        (ModelYearTo is null || year <= ModelYearTo) &&
        (EngineVariant is null || StringComparer.OrdinalIgnoreCase.Equals(EngineVariant, variant?.Trim())) &&
        (OperatingProfile is null || StringComparer.OrdinalIgnoreCase.Equals(OperatingProfile, profile?.Trim()));

    public void Publish(string actor)
    {
        PublishedAt = DateTime.UtcNow;
        Touch(actor);
    }

    public void Retire(string actor)
    {
        Deactivate(actor);
        Touch(actor);
    }

    private void Touch(string actor)
    {
        Revision = Guid.NewGuid();
        SetUpdated(actor);
    }
}

public sealed class VehicleMaintenanceTemplateItem
{
    public Guid TemplateId { get; private set; }
    public ServiceTypeEnum ServiceType { get; private set; }
    public int? IntervalKm { get; private set; }
    public int? IntervalMonths { get; private set; }

    private VehicleMaintenanceTemplateItem() { }

    public VehicleMaintenanceTemplateItem(Guid templateId, ServiceTypeEnum serviceType, int? km, int? months)
    {
        TemplateId = templateId;
        ServiceType = serviceType;
        SetIntervals(km, months);
    }

    public void SetIntervals(int? km, int? months)
    {
        IntervalKm = km;
        IntervalMonths = months;
    }
}
