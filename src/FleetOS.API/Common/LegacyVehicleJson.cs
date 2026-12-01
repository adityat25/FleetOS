using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace FleetOS.API.Common;

internal static class LegacyVehicleJson
{
    private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["vehicleId"] = "truckId",
        ["vehicleNumber"] = "truckNumber",
        ["vehicleCategory"] = "truckCategory",
        ["vehicleLoanId"] = "truckLoanId",
        ["vehicleOdometerHistoryId"] = "truckOdometerHistoryId",
        ["totalVehicles"] = "totalTrucks",
        ["availableVehicles"] = "availableTrucks",
        ["vehiclesOnTrip"] = "trucksOnTrip",
        ["breakdownVehicles"] = "breakdownTrucks",
        ["maintenanceVehicles"] = "maintenanceTrucks",
        ["revenuePerVehicle"] = "revenuePerTruck"
    };

    public static void AddAliases(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object ||
            type.Type.Namespace?.StartsWith("FleetOS.Application.Features.", StringComparison.Ordinal) != true)
            return;

        foreach (var property in type.Properties.ToArray())
        {
            if (!Names.TryGetValue(property.Name, out var name))
                continue;

            var alias = type.CreateJsonPropertyInfo(property.PropertyType, name);
            alias.Get = property.Get;
            alias.ShouldSerialize = property.ShouldSerialize;
            alias.Set = property.Set;
            if (type.Type.Name.EndsWith("Request", StringComparison.Ordinal) && property.Get is { } get && property.Set is { } set)
            {
                var defaultValue = property.PropertyType.IsValueType ? Activator.CreateInstance(property.PropertyType) : null;
                property.Set = alias.Set = (owner, value) =>
                {
                    var existing = get(owner);
                    if (!Equals(existing, defaultValue) && !Equals(existing, value))
                        throw new JsonException($"Conflicting values for {property.Name} and {name}.");
                    set(owner, value);
                };
            }
            type.Properties.Add(alias);
        }
    }
}
