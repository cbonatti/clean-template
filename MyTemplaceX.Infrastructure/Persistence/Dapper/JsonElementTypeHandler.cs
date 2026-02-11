using Dapper;
using System.Data;
using System.Text.Json;

namespace MyTemplaceX.Infrastructure.Persistence.Dapper;

/// <summary>
/// Dapper TypeHandler for JsonElement? to handle PostgreSQL JSONB columns.
/// This handler automatically converts between string (from database) and JsonElement? (to C#).
/// </summary>
public class JsonElementTypeHandler : SqlMapper.TypeHandler<JsonElement?>
{
    /// <summary>
    /// Converts a JsonElement? to a string for database storage.
    /// </summary>
    public override void SetValue(IDbDataParameter parameter, JsonElement? value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        if (value == null || !value.HasValue)
        {
            parameter.Value = DBNull.Value;
        }
        else
        {
            parameter.Value = value.Value.GetRawText();
            parameter.DbType = DbType.String;
        }
    }

    /// <summary>
    /// Converts a database value (string or DBNull) to JsonElement?.
    /// </summary>
    public override JsonElement? Parse(object value)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }

        if (value is string str)
        {
            if (string.IsNullOrWhiteSpace(str))
            {
                return null;
            }

            try
            {
                using JsonDocument doc = JsonDocument.Parse(str);
                return doc.RootElement.Clone();
            }
            catch (JsonException)
            {
                // If parsing fails, return null instead of throwing
                // This allows the code to handle invalid JSON gracefully
                return null;
            }
        }

        // If value is already a JsonElement, return it
        if (value is JsonElement element)
        {
            return element.Clone();
        }

        // Try to convert to string and parse
        string? stringValue = value.ToString();
        if (string.IsNullOrWhiteSpace(stringValue))
        {
            return null;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(stringValue);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
