using FluentAssertions;
using MyTemplaceX.API.Attributes;
using System.Reflection;

namespace MyTemplaceX.API.Tests.Attributes;

public class RequireMemberAttributeTests
{
    [Fact]
    public void RequireMemberAttribute_CanBeInstantiated()
    {
        // Act
        RequireMemberAttribute attribute = new();

        // Assert
        attribute.Should().NotBeNull();
    }

    [Fact]
    public void RequireMemberAttribute_HasCorrectAttributeUsage()
    {
        // Arrange
        AttributeUsageAttribute? attributeUsage = (AttributeUsageAttribute?)Attribute.GetCustomAttribute(
            typeof(RequireMemberAttribute), typeof(AttributeUsageAttribute));

        // Assert
        attributeUsage.Should().NotBeNull();
        attributeUsage!.ValidOn.Should().HaveFlag(AttributeTargets.Class);
        attributeUsage.ValidOn.Should().HaveFlag(AttributeTargets.Method);
        attributeUsage.AllowMultiple.Should().BeFalse();
        attributeUsage.Inherited.Should().BeTrue();
    }

    [Fact]
    public void RequireMemberAttribute_CanBeAppliedToClass()
    {
        // Arrange & Act
        object? attribute = typeof(TestClassWithMemberAttribute)
            .GetCustomAttributes(typeof(RequireMemberAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireMemberAttribute>();
    }

    [Fact]
    public void RequireMemberAttribute_CanBeAppliedToMethod()
    {
        // Arrange & Act
        MethodInfo? methodInfo = typeof(TestClassWithMethodAttribute)
            .GetMethod(nameof(TestClassWithMethodAttribute.MemberMethod));
        object? attribute = methodInfo?
            .GetCustomAttributes(typeof(RequireMemberAttribute), false)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
        attribute.Should().BeOfType<RequireMemberAttribute>();
    }

    [Fact]
    public void RequireMemberAttribute_IsInheritedByDerivedClass()
    {
        // Arrange & Act
        object? attribute = typeof(DerivedClassFromMember)
            .GetCustomAttributes(typeof(RequireMemberAttribute), true)
            .FirstOrDefault();

        // Assert
        attribute.Should().NotBeNull();
    }

    #region Test Helper Classes

    [RequireMember]
    private class TestClassWithMemberAttribute
    {
    }

    private class TestClassWithMethodAttribute
    {
        [RequireMember]
        public void MemberMethod() { }
    }

    private class DerivedClassFromMember : TestClassWithMemberAttribute
    {
    }

    #endregion
}
