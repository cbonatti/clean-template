using FluentAssertions;
using MyTemplaceX.Infrastructure.Extensions;

namespace MyTemplaceX.Infrastructure.Tests.Extensions;

// Classes auxiliares para testes
public class TestEntityWithDateTime
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TestEntityWithNullableDateTime
{
    public Guid Id { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class TestEntityWithBothDateTimeTypes
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class TestEntityWithoutDateTime
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DateTimeExtensionsTests
{
    [Fact]
    public void ToUtc_WhenDateTimeIsAlreadyUtc_ReturnsSameDateTime()
    {
        DateTime utcDateTime = DateTime.UtcNow;

        DateTime result = utcDateTime.ToUtc();

        result.Should().Be(utcDateTime);
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void ToUtc_WhenDateTimeIsUnspecified_ConvertsToUtc()
    {
        DateTime unspecifiedDateTime = new(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);

        DateTime result = unspecifiedDateTime.ToUtc();

        result.Kind.Should().Be(DateTimeKind.Utc);
        result.Should().Be(unspecifiedDateTime);
    }

    [Fact]
    public void ToUtc_WhenDateTimeIsLocal_ConvertsToUtc()
    {
        DateTime localDateTime = DateTime.Now;

        DateTime result = localDateTime.ToUtc();

        result.Kind.Should().Be(DateTimeKind.Utc);
        result.Should().BeCloseTo(localDateTime.ToUniversalTime(), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityIsNull_ReturnsNull()
    {
        TestEntityWithDateTime? entity = null;

        TestEntityWithDateTime result = entity!.EnsureDateTimeUtc();

        result.Should().BeNull();
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasDateTimeProperties_ConvertsAllToUtc()
    {
        // Arrange
        DateTime unspecifiedDateTime = new(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);
        DateTime localDateTime = DateTime.Now;

        TestEntityWithDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = unspecifiedDateTime,
            UpdatedAt = localDateTime
        };

        // Act
        TestEntityWithDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.CreatedAt.Should().Be(unspecifiedDateTime);
        result.UpdatedAt.Should().BeCloseTo(localDateTime.ToUniversalTime(), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasNullableDateTimeProperties_ConvertsNonNullValuesToUtc()
    {
        // Arrange
        DateTime unspecifiedDateTime = new(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);
        DateTime localDateTime = DateTime.Now;

        TestEntityWithNullableDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            DeletedAt = unspecifiedDateTime,
            CompletedAt = localDateTime
        };

        // Act
        TestEntityWithNullableDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.DeletedAt.Should().NotBeNull();
        result.DeletedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        result.CompletedAt.Should().NotBeNull();
        result.CompletedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        result.DeletedAt.Value.Should().Be(unspecifiedDateTime);
        result.CompletedAt.Value.Should().BeCloseTo(localDateTime.ToUniversalTime(), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasNullNullableDateTime_DoesNotThrow()
    {
        // Arrange
        TestEntityWithNullableDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            DeletedAt = null,
            CompletedAt = null
        };

        // Act
        TestEntityWithNullableDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.DeletedAt.Should().BeNull();
        result.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasBothDateTimeTypes_ConvertsAllToUtc()
    {
        // Arrange
        DateTime unspecifiedDateTime = new(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);
        DateTime localDateTime = DateTime.Now;

        TestEntityWithBothDateTimeTypes entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = unspecifiedDateTime,
            UpdatedAt = localDateTime,
            DeletedAt = unspecifiedDateTime,
            CompletedAt = localDateTime
        };

        // Act
        TestEntityWithBothDateTimeTypes result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.DeletedAt.Should().NotBeNull();
        result.DeletedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
        result.CompletedAt.Should().NotBeNull();
        result.CompletedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasNoDateTimeProperties_DoesNotThrow()
    {
        // Arrange
        TestEntityWithoutDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "Test",
            Count = 42
        };

        // Act
        TestEntityWithoutDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.Name.Should().Be("Test");
        result.Count.Should().Be(42);
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenDateTimeIsAlreadyUtc_DoesNotChange()
    {
        // Arrange
        DateTime utcDateTime = DateTime.UtcNow;
        TestEntityWithDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = utcDateTime,
            UpdatedAt = utcDateTime
        };

        // Act
        TestEntityWithDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.CreatedAt.Should().Be(utcDateTime);
        result.UpdatedAt.Should().Be(utcDateTime);
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EnsureDateTimeUtc_SupportsMethodChaining()
    {
        // Arrange
        TestEntityWithDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified),
            UpdatedAt = DateTime.Now
        };

        // Act
        TestEntityWithDateTime result = entity.EnsureDateTimeUtc().EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityHasReadOnlyProperty_IgnoresIt()
    {
        // Arrange
        TestEntityWithReadOnlyDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified)
        };

        // Act
        TestEntityWithReadOnlyDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        // ReadOnlyProperty não deve ser alterada (não tem setter)
        result.ReadOnlyProperty.Kind.Should().Be(DateTimeKind.Unspecified);
        // Mas CreatedAt deve ser convertido
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void EnsureDateTimeUtc_WhenEntityIsDerivedType_ConvertsAllDateTimePropertiesInHierarchy()
    {
        // Arrange: derived type uses GetType() so cache is per runtime type; base + derived DateTime props must be converted
        DateTime unspecifiedBase = new(2024, 1, 1, 10, 0, 0, DateTimeKind.Unspecified);
        DateTime unspecifiedDerived = new(2024, 6, 15, 14, 30, 0, DateTimeKind.Unspecified);

        TestEntityDerivedWithDateTime entity = new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = unspecifiedBase,
            UpdatedAt = unspecifiedBase,
            DerivedAt = unspecifiedDerived
        };

        // Act
        TestEntityDerivedWithDateTime result = entity.EnsureDateTimeUtc();

        // Assert
        result.Should().BeSameAs(entity);
        result.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.UpdatedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.DerivedAt.Kind.Should().Be(DateTimeKind.Utc);
        result.DerivedAt.Should().Be(unspecifiedDerived);
    }
}

// Classe auxiliar para testar propriedades read-only
public class TestEntityWithReadOnlyDateTime
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ReadOnlyProperty { get; } = new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Unspecified);
}

// Derived type to test EnsureDateTimeUtc with GetType() and per-type cache
public class TestEntityDerivedWithDateTime : TestEntityWithDateTime
{
    public DateTime DerivedAt { get; set; }
}

