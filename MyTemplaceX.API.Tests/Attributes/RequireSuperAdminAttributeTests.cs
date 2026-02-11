using FluentAssertions;
using MyTemplaceX.API.Attributes;
using System.Reflection;

namespace MyTemplaceX.API.Tests.Attributes;

public class RequireSuperAdminAttributeTests
{
    [Fact]
    public void RequireSuperAdminAttribute_CanBeInstantiated()
    {
        // Act
        RequireSuperAdminAttribute attribute = new();

        // Assert
        attribute.Should().NotBeNull();
    }

    [Fact]
    public void RequireSuperAdminAttribute_HasCorrectAttributeUsage()
    {
        // Arrange
        AttributeUsageAttribute? attributeUsage = (AttributeUsageAttribute?)Attribute.GetCustomAttribute(
            typeof(RequireSuperAdminAttribute), typeof(AttributeUsageAttribute));

        // Assert
        attributeUsage.Should().NotBeNull();
        attributeUsage!.ValidOn.Should().HaveFlag(AttributeTargets.Class);
        attributeUsage.ValidOn.Should().HaveFlag(AttributeTargets.Method);
        attributeUsage.AllowMultiple.Should().BeFalse();
        attributeUsage.Inherited.Should().BeTrue();
    }

    [Fact]
    public void RequireSuperAdminAttribute_CanBeAppliedToClass()
    {
        // Arrange & Act
        object? attribute = typeof(TestClassWithSuperAdminAttribute)
            .GetCustomAttributes(typeof(RequireSuperAdminAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireSuperAdminAttribute>();
    }

    [Fact]
    public void RequireSuperAdminAttribute_CanBeAppliedToMethod()
    {
        // Arrange & Act
        MethodInfo? methodInfo = typeof(TestClassWithMethodAttribute)
            .GetMethod(nameof(TestClassWithMethodAttribute.SuperAdminMethod));
        object? attribute = methodInfo?
            .GetCustomAttributes(typeof(RequireSuperAdminAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireSuperAdminAttribute>();
    }

    [Fact]
    public void RequireSuperAdminAttribute_IsInheritedByDerivedClass()
    {
        // Arrange & Act
        object? attribute = typeof(DerivedClassFromSuperAdmin)
            .GetCustomAttributes(typeof(RequireSuperAdminAttribute), true)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
    }

    #region Test Helper Classes

    [RequireSuperAdmin]
    private class TestClassWithSuperAdminAttribute
    {
    }

    private class TestClassWithMethodAttribute
    {
        [RequireSuperAdmin]
        public void SuperAdminMethod() { }
    }

    private class DerivedClassFromSuperAdmin : TestClassWithSuperAdminAttribute
    {
    }

    #endregion
}
