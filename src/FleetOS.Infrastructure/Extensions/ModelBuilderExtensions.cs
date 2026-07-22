using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FleetOS.Infrastructure.Persistence.Extensions;

public static class ModelBuilderExtensions
{
    public static void ApplyEnumConversions(
        this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var propertyType =
                    Nullable.GetUnderlyingType(property.ClrType)
                    ?? property.ClrType;

                if (propertyType.IsEnum)
                {
                    var converter =
                        (ValueConverter)Activator.CreateInstance(
                            typeof(EnumToStringConverter<>)
                                .MakeGenericType(propertyType))!;

                    property.SetValueConverter(converter);
                    property.SetMaxLength(30);
                }
            }
        }
    }
}