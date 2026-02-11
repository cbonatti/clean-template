using FluentAssertions;
using MyTemplaceX.API.Attributes;
using System.Reflection;

namespace MyTemplaceX.API.Tests.Attributes;

public class RequireAdminAttributeTests
{
    [Fact]
    public void RequireAdminAttribute_CanBeInstantiated()
    {
        // Act
        RequireAdminAttribute attribute = new();

        // Assert
        attribute.Should().NotBeNull();
    }

    [Fact]
    public void RequireAdminAttribute_HasCorrectAttributeUsage()
    {
        // Arrange
        AttributeUsageAttribute? attributeUsage = (AttributeUsageAttribute?)Attribute.GetCustomAttribute(
            typeof(RequireAdminAttribute), typeof(AttributeUsageAttribute));

        // Assert
        attributeUsage.Should().NotBeNull();
        attributeUsage!.ValidOn.Should().HaveFlag(AttributeTargets.Class);
        attributeUsage.ValidOn.Should().HaveFlag(AttributeTargets.Method);
        attributeUsage.AllowMultiple.Should().BeFalse();
        attributeUsage.Inherited.Should().BeTrue();
    }

    [Fact]
    public void RequireAdminAttribute_CanBeAppliedToClass()
    {
        // Arrange & Act
        object? attribute = typeof(TestClassWithAdminAttribute)
            .GetCustomAttributes(typeof(RequireAdminAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireAdminAttribute>();
    }

    [Fact]
    public void RequireAdminAttribute_CanBeAppliedToMethod()
    {
        // Arrange & Act
        MethodInfo? methodInfo = typeof(TestClassWithMethodAttribute)
            .GetMethod(nameof(TestClassWithMethodAttribute.AdminMethod));
        object? attribute = methodInfo?
            .GetCustomAttributes(typeof(RequireAdminAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireAdminAttribute>();
    }

    [Fact]
    public void RequireAdminAttribute_IsInheritedByDerivedClass()
    {
        // Arrange & Act
        object? attribute = typeof(DerivedClassFromAdmin)
            .GetCustomAttributes(typeof(RequireAdminAttribute), true)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
    }

    #region Test Helper Classes

    [RequireAdmin]
    private class TestClassWithAdminAttribute
    {
    }

    private class TestClassWithMethodAttribute
    {
        [RequireAdmin]
        public void AdminMethod() { }
    }

    private class DerivedClassFromAdmin : TestClassWithAdminAttribute
    {
    }

    #endregion
}
