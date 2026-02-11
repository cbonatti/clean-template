using FluentAssertions;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using Xunit;

namespace MyTemplaceX.API.Tests.Mapping;

public class MemberMappingExtensionsTests
{
    [Fact]
    public void ToMemberResponse_WhenValidMember_ReturnsMappedResponse()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        DateTime dateAdded = DateTime.UtcNow.AddDays(-10);
        DateTime? lastLogin = DateTime.UtcNow.AddHours(-2);
        MemberUser member = new(
            id,
            "https://example.com/image.png",
            "John Doe",
            "john@example.com",
            "admin",
            true,
            dateAdded,
            lastLogin);

        // Act
        MyTemplaceX.Contracts.Responses.Members.MemberResponse result = member.ToMemberResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(id);
        result.Image.Should().Be("https://example.com/image.png");
        result.Name.Should().Be("John Doe");
        result.Email.Should().Be("john@example.com");
        result.Role.Should().Be("admin");
        result.IsOwner.Should().BeTrue();
        result.DateAdded.Should().Be(dateAdded);
        result.LastLogin.Should().Be(lastLogin);
    }

    [Fact]
    public void ToMemberResponse_WhenMemberNull_ReturnsEmptyResponse()
    {
        // Arrange
        MemberUser? member = null;

        // Act
        MyTemplaceX.Contracts.Responses.Members.MemberResponse result = member!.ToMemberResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(default(Guid));
        result.Name.Should().BeNullOrEmpty();
    }

    [Fact]
    public void ToMemberResponse_WhenMemberWithNullImage_ReturnsResponseWithNullImage()
    {
        // Arrange
        MemberUser member = new(
            Guid.NewGuid(),
            null!,
            "Jane",
            "jane@example.com",
            "member",
            false,
            DateTime.UtcNow,
            null);

        // Act
        MyTemplaceX.Contracts.Responses.Members.MemberResponse result = member.ToMemberResponse();

        // Assert
        result.Image.Should().BeNull();
        result.LastLogin.Should().BeNull();
    }
}
