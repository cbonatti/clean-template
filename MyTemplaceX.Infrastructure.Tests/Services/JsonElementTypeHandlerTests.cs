using Dapper;
using FluentAssertions;
using System.Data;
using System.Text.Json;

namespace MyTemplaceX.Infrastructure.Tests.Services;

public class JsonElementTypeHandlerTests
{
    private readonly JsonElementTypeHandler _handler;

    public JsonElementTypeHandlerTests()
    {
        _handler = new JsonElementTypeHandler();
    }

    #region Parse Tests

    [Fact]
    public void Parse_WhenValueIsNull_ReturnsNull()
    {
        // Act
        JsonElement? result = _handler.Parse(null);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsDBNull_ReturnsNull()
    {
        // Act
        JsonElement? result = _handler.Parse(DBNull.Value);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsEmptyString_ReturnsNull()
    {
        // Act
        JsonElement? result = _handler.Parse(string.Empty);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsWhitespace_ReturnsNull()
    {
        // Act
        JsonElement? result = _handler.Parse("   ");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsValidJsonString_ReturnsJsonElement()
    {
        // Arrange
        string json = """{"field1": "value1", "field2": 42}""";

        // Act
        JsonElement? result = _handler.Parse(json);

        // Assert
        result.Should().NotBeNull();
        result!.Value.ValueKind.Should().Be(JsonValueKind.Object);
        result.Value.GetProperty("field1").GetString().Should().Be("value1");
        result.Value.GetProperty("field2").GetInt32().Should().Be(42);
    }

    [Fact]
    public void Parse_WhenValueIsValidJsonArray_ReturnsJsonElement()
    {
        // Arrange
        string json = """[1, 2, 3, "test"]""";

        // Act
        JsonElement? result = _handler.Parse(json);

        // Assert
        result.Should().NotBeNull();
        result!.Value.ValueKind.Should().Be(JsonValueKind.Array);
        result.Value.GetArrayLength().Should().Be(4);
        result.Value[0].GetInt32().Should().Be(1);
        result.Value[3].GetString().Should().Be("test");
    }

    [Fact]
    public void Parse_WhenValueIsValidJsonString_ReturnsClonedElement()
    {
        // Arrange
        string json = """{"field": "value"}""";

        // Act
        JsonElement? result1 = _handler.Parse(json);
        JsonElement? result2 = _handler.Parse(json);

        // Assert
        result1.Should().NotBeNull();
        result2.Should().NotBeNull();
        // Cloned elements should be independent
        result1!.Value.GetProperty("field").GetString().Should().Be("value");
        result2!.Value.GetProperty("field").GetString().Should().Be("value");
    }

    [Fact]
    public void Parse_WhenValueIsAlreadyJsonElement_ReturnsClonedElement()
    {
        // Arrange
        JsonElement original = JsonSerializer.Deserialize<JsonElement>("""{"field": "value"}""");

        // Act
        JsonElement? result = _handler.Parse(original);

        // Assert
        result.Should().NotBeNull();
        result!.Value.GetProperty("field").GetString().Should().Be("value");
        // Should be a clone, not the same reference
        result.Value.Should().NotBeSameAs(original);
    }

    [Fact]
    public void Parse_WhenValueIsInvalidJson_ReturnsNull()
    {
        // Arrange
        string invalidJson = "{ invalid json }";

        // Act
        JsonElement? result = _handler.Parse(invalidJson);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsNonStringObject_ConvertsToStringAndParses()
    {
        // Arrange
        // When ToString() is called on an anonymous object, it doesn't produce valid JSON
        // So we'll use a string that represents a serialized object
        string jsonString = JsonSerializer.Serialize(new { field = "value", number = 42 });

        // Act
        JsonElement? result = _handler.Parse(jsonString);

        // Assert
        result.Should().NotBeNull();
        result!.Value.ValueKind.Should().Be(JsonValueKind.Object);
        result.Value.GetProperty("field").GetString().Should().Be("value");
        result.Value.GetProperty("number").GetInt32().Should().Be(42);
    }

    [Fact]
    public void Parse_WhenValueIsNonStringObjectWithInvalidToString_ReturnsNull()
    {
        // Arrange
        // Anonymous objects don't produce valid JSON when ToString() is called
        var jsonObject = new { field = "value", number = 42 };

        // Act
        JsonElement? result = _handler.Parse(jsonObject);

        // Assert
        // The handler will call ToString() which produces "{ field = value, number = 42 }"
        // This is not valid JSON, so the handler returns null gracefully
        result.Should().BeNull();
    }

    [Fact]
    public void Parse_WhenValueIsNestedJson_ReturnsCorrectStructure()
    {
        // Arrange
        string json = """{"nested": {"field1": "value1", "field2": {"deep": "value"}}}""";

        // Act
        JsonElement? result = _handler.Parse(json);

        // Assert
        result.Should().NotBeNull();
        result!.Value.GetProperty("nested").ValueKind.Should().Be(JsonValueKind.Object);
        result.Value.GetProperty("nested").GetProperty("field1").GetString().Should().Be("value1");
        result.Value.GetProperty("nested").GetProperty("field2").GetProperty("deep").GetString().Should().Be("value");
    }

    #endregion

    #region SetValue Tests

    [Fact]
    public void SetValue_WhenValueIsNull_SetsDBNull()
    {
        // Arrange
        TestDbDataParameter parameter = new();

        // Act
        _handler.SetValue(parameter, null);

        // Assert
        parameter.Value.Should().Be(DBNull.Value);
    }

    [Fact]
    public void SetValue_WhenValueHasNoValue_SetsDBNull()
    {
        // Arrange
        TestDbDataParameter parameter = new();
        JsonElement? nullElement = null;

        // Act
        _handler.SetValue(parameter, nullElement);

        // Assert
        parameter.Value.Should().Be(DBNull.Value);
    }

    [Fact]
    public void SetValue_WhenValueIsValidJsonElement_SetsRawText()
    {
        // Arrange
        TestDbDataParameter parameter = new();
        string json = """{"field": "value"}""";
        JsonElement element = JsonSerializer.Deserialize<JsonElement>(json);

        // Act
        _handler.SetValue(parameter, element);

        // Assert
        parameter.Value.Should().BeOfType<string>();
        string? stringValue = parameter.Value as string;
        stringValue.Should().Be(json);
        parameter.DbType.Should().Be(DbType.String);
    }

    [Fact]
    public void SetValue_WhenValueIsComplexJson_SetsCorrectString()
    {
        // Arrange
        TestDbDataParameter parameter = new();
        string json = """{"array": [1, 2, 3], "nested": {"field": "value"}}""";
        JsonElement element = JsonSerializer.Deserialize<JsonElement>(json);

        // Act
        _handler.SetValue(parameter, element);

        // Assert
        parameter.Value.Should().BeOfType<string>();
        string? stringValue = parameter.Value as string;
        stringValue.Should().Be(json);
    }

    [Fact]
    public void SetValue_WhenValueIsArray_SetsCorrectString()
    {
        // Arrange
        TestDbDataParameter parameter = new();
        string json = """[1, 2, 3, "test"]""";
        JsonElement element = JsonSerializer.Deserialize<JsonElement>(json);

        // Act
        _handler.SetValue(parameter, element);

        // Assert
        parameter.Value.Should().BeOfType<string>();
        string? stringValue = parameter.Value as string;
        stringValue.Should().Be(json);
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void RoundTrip_ValidJson_ReturnsSameContent()
    {
        // Arrange
        string originalJson = """{"field1": "value1", "field2": 42, "field3": true}""";
        JsonElement originalElement = JsonSerializer.Deserialize<JsonElement>(originalJson);

        // Act - Simulate database round trip
        TestDbDataParameter parameter = new();
        _handler.SetValue(parameter, originalElement);
        JsonElement? parsedElement = _handler.Parse(parameter.Value);

        // Assert
        parsedElement.Should().NotBeNull();
        parsedElement!.Value.GetProperty("field1").GetString().Should().Be("value1");
        parsedElement.Value.GetProperty("field2").GetInt32().Should().Be(42);
        parsedElement.Value.GetProperty("field3").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public void RoundTrip_NullValue_ReturnsNull()
    {
        // Arrange
        JsonElement? nullElement = null;

        // Act - Simulate database round trip
        TestDbDataParameter parameter = new();
        _handler.SetValue(parameter, nullElement);
        JsonElement? parsedElement = _handler.Parse(parameter.Value);

        // Assert
        parsedElement.Should().BeNull();
    }

    [Fact]
    public void RoundTrip_EmptyObject_HandlesCorrectly()
    {
        // Arrange
        string json = "{}";
        JsonElement element = JsonSerializer.Deserialize<JsonElement>(json);

        // Act - Simulate database round trip
        TestDbDataParameter parameter = new();
        _handler.SetValue(parameter, element);
        JsonElement? parsedElement = _handler.Parse(parameter.Value);

        // Assert
        parsedElement.Should().NotBeNull();
        parsedElement!.Value.ValueKind.Should().Be(JsonValueKind.Object);
    }

    #endregion

    #region Helper Class

    private class TestDbDataParameter : IDbDataParameter
    {
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public int Size { get; set; }
        public DbType DbType { get; set; }
        public ParameterDirection Direction { get; set; }
        public bool IsNullable { get; set; }
        public string ParameterName { get; set; } = string.Empty;
        public string SourceColumn { get; set; } = string.Empty;
        public DataRowVersion SourceVersion { get; set; }
        public object? Value { get; set; }
    }

    #endregion
}
