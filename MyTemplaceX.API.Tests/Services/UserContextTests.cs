using FluentAssertions;
using MyTemplaceX.API.Services;
using Microsoft.AspNetCore.Http;
using Moq;

namespace MyTemplaceX.API.Tests.Services;

public class UserContextTests
{
    [Fact]
    public void Constructor_WhenHttpContextIsNull_ThrowsInvalidOperationException()
    {
        // Arrange
        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        // Act
        Func<UserContext> act = () => new UserContext(mockAccessor.Object);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("HttpContext is not available");
    }

    [Fact]
    public void Constructor_WhenUserIdNotInContext_ShouldReturnGuidEmpty()
    {
        // Arrange
        DefaultHttpContext context = new();
        context.Items["OrganizationId"] = Guid.NewGuid();
        // UserId is not set

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        Func<UserContext> act = () => new UserContext(mockAccessor.Object);

        // Assert
        act.Should().Throw<UnauthorizedAccessException>();
    }

    [Fact]
    public void Constructor_WhenOrganizationIdNotInContext_ShouldReturnGuidEmpty()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        DefaultHttpContext context = new();
        context.Items["UserId"] = userId;
        // OrganizationId is not set

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.UserId.Should().Be(userId);
        userContext.OrganizationId.Should().Be(Guid.Empty);
    }

    [Fact]
    public void Constructor_WhenAllRequiredValuesPresent_CreatesUserContext()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();

        DefaultHttpContext context = new();
        context.Items["UserId"] = userId;
        context.Items["OrganizationId"] = organizationId;

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.UserId.Should().Be(userId);
        userContext.OrganizationId.Should().Be(organizationId);
    }

    [Fact]
    public void Constructor_SetsUserNameFromContext()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["UserName"] = "John Doe";

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.UserName.Should().Be("John Doe");
    }

    [Fact]
    public void Constructor_SetsRoleFromContext()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["Role"] = "admin";

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.Role.Should().Be("admin");
    }

    [Fact]
    public void Constructor_WhenIsSuperAdminIsTrue_SetsIsSuperAdminToTrue()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["IsSuperAdmin"] = true;

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.IsSuperAdmin.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WhenIsSuperAdminIsFalse_SetsIsSuperAdminToFalse()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["IsSuperAdmin"] = false;

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.IsSuperAdmin.Should().BeFalse();
    }

    [Fact]
    public void Constructor_WhenIsSuperAdminNotSet_SetsIsSuperAdminToFalse()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        // IsSuperAdmin is not set

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.IsSuperAdmin.Should().BeFalse();
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("Admin", true)]
    [InlineData("ADMIN", true)]
    [InlineData("superAdmin", true)]
    [InlineData("superadmin", true)]
    [InlineData("SUPERADMIN", true)]
    [InlineData("member", false)]
    [InlineData("user", false)]
    [InlineData(null, false)]
    public void Constructor_SetsIsAdminBasedOnRole(string? role, bool expectedIsAdmin)
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["Role"] = role;
        context.Items["IsSuperAdmin"] = false;

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.IsAdmin.Should().Be(expectedIsAdmin);
    }

    [Fact]
    public void Constructor_WhenIsSuperAdminTrue_SetsIsAdminToTrue()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        context.Items["Role"] = "member"; // Not admin role
        context.Items["IsSuperAdmin"] = true;

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.IsAdmin.Should().BeTrue();
    }

    [Fact]
    public void Constructor_WhenUserNameNotSet_ReturnsNull()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        // UserName is not set

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.UserName.Should().BeNull();
    }

    [Fact]
    public void Constructor_WhenRoleNotSet_ReturnsNull()
    {
        // Arrange
        DefaultHttpContext context = CreateValidHttpContext();
        // Role is not set

        Mock<IHttpContextAccessor> mockAccessor = new();
        mockAccessor.Setup(a => a.HttpContext).Returns(context);

        // Act
        UserContext userContext = new(mockAccessor.Object);

        // Assert
        userContext.Role.Should().BeNull();
    }

    private static DefaultHttpContext CreateValidHttpContext()
    {
        DefaultHttpContext context = new();
        context.Items["UserId"] = Guid.NewGuid();
        context.Items["OrganizationId"] = Guid.NewGuid();
        return context;
    }
}
