using System.Collections.Concurrent;
using System.Reflection;

namespace MyTemplaceX.Infrastructure.Extensions;

public static class DateTimeExtensions
{
    /// <summary>
    /// Cache de PropertyInfo para evitar reflection repetida por tipo
    /// </summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _dateTimePropertiesCache = new();

    public static DateTime ToUtc(this DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Utc)
        {
            return dateTime;
        }

        return dateTime.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
            : dateTime.ToUniversalTime();
    }

    /// <summary>
    /// Garante que todas as propriedades DateTime e DateTime? de uma entidade estejam em UTC.
    /// Usa reflection com cache para encontrar e converter automaticamente todas as propriedades DateTime.
    /// </summary>
    /// <typeparam name="T">Tipo da entidade</typeparam>
    /// <param name="entity">Entidade a ser processada</param>
    /// <returns>A mesma instância da entidade (para permitir method chaining)</returns>
    public static T EnsureDateTimeUtc<T>(this T entity) where T : class
    {
        if (entity == null)
        {
            return entity!;
        }

        // Usar GetType() para pegar o tipo real da instância, não o tipo genérico
        // Isso garante que o cache funcione corretamente com tipos derivados
        Type type = entity.GetType();

        // Usar cache para evitar GetProperties() repetido para o mesmo tipo
        PropertyInfo[] dateTimeProperties = _dateTimePropertiesCache.GetOrAdd(type, t =>
        {
            return t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => (p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?))
                         && p.CanRead && p.CanWrite)
                .ToArray();
        });

        foreach (PropertyInfo property in dateTimeProperties)
        {
            object? value = property.GetValue(entity);
            // Pattern matching funciona tanto para DateTime quanto DateTime? (quando não é null)
            if (value is DateTime dateTime)
            {
                DateTime utcDateTime = dateTime.ToUtc();
                property.SetValue(entity, utcDateTime);
            }
        }

        return entity;
    }
}
