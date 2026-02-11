using FluentAssertions;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Invitations.Commands.CreateInvitation;
using MyTemplaceX.Application.Invitations.Commands.UpdateInvitation;
using MyTemplaceX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplaceX.Contracts.Requests.Invitations;
using MyTemplaceX.Domain.Entities;
using Xunit;

namespace MyTemplaceX.API.Tests.Mapping;

public class InvitationMappingExtensionsTests
{
    [Fact]
    public void ToInvitationResponse_WhenValidEntity_ReturnsMappedResponse()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        Guid orgId = Guid.NewGuid();
        DateTime lastSentAt = DateTime.UtcNow;
        DateTime createdAt = DateTime.UtcNow;
        DateTime updatedAt = DateTime.UtcNow.AddHours(1);
        Guid token = Guid.NewGuid();
        Invitation entity = new()
        {
            Id = id,
            OrganizationId = orgId,
            Token = token,
            Email = "user@example.com",
            Role = "member",
            Status = "pending",
            LastSentAt = lastSentAt,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.InvitationResponse result = entity.ToInvitationResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(id);
        result.OrganizationId.Should().Be(orgId);
        result.Token.Should().Be(token);
        result.Email.Should().Be("user@example.com");
        result.Role.Should().Be("member");
        result.Status.Should().Be("pending");
        result.LastSentAt.Should().Be(lastSentAt);
        result.CreatedAt.Should().Be(createdAt);
        result.UpdatedAt.Should().Be(updatedAt);
        result.OrganizationName.Should().BeNull();
    }

    [Fact]
    public void ToInvitationResponse_WhenEntityNull_ReturnsEmptyResponse()
    {
        // Arrange
        Invitation? entity = null;

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.InvitationResponse result = entity!.ToInvitationResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(default(Guid));
    }

    [Fact]
    public void ToInvitationResponse_WhenValidEntityWithOrganizationName_ReturnsMappedResponseWithOrganizationName()
    {
        // Arrange
        Invitation entity = new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = Guid.NewGuid(),
            Token = Guid.NewGuid(),
            Email = "user@example.com",
            Role = "admin",
            Status = "accepted",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        string organizationName = "Acme Corp";

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.InvitationResponse result = entity.ToInvitationResponse(organizationName);

        // Assert
        result.OrganizationName.Should().Be("Acme Corp");
    }

    [Fact]
    public void ToInvitationResponse_WhenEntityNullWithOrganizationName_ReturnsEmptyResponse()
    {
        // Arrange
        Invitation? entity = null;
        string organizationName = "Org";

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.InvitationResponse result = entity!.ToInvitationResponse(organizationName);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(default(Guid));
    }

    [Fact]
    public void ToAcceptInvitationResponse_WhenValidQuery_ReturnsMappedResponse()
    {
        // Arrange
        Guid orgId = Guid.NewGuid();
        InvitationAccepted query = new("acme-corp", orgId, "member");

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.AcceptInvitationResponse result = query.ToAcceptInvitationResponse();

        // Assert
        result.Should().NotBeNull();
        result.OrganizationSlug.Should().Be("acme-corp");
        result.OrganizationId.Should().Be(orgId);
        result.Role.Should().Be("member");
    }

    [Fact]
    public void ToAcceptInvitationResponse_WhenQueryNull_ReturnsEmptyResponse()
    {
        // Arrange
        InvitationAccepted? query = null;

        // Act
        MyTemplaceX.Contracts.Responses.Invitations.AcceptInvitationResponse result = query!.ToAcceptInvitationResponse();

        // Assert
        result.Should().NotBeNull();
        result.OrganizationSlug.Should().BeNullOrEmpty();
        result.OrganizationId.Should().Be(default(Guid));
    }

    [Fact]
    public void ToCommand_WhenCreateInvitationRequest_ReturnsCreateInvitationCommand()
    {
        // Arrange
        CreateInvitationRequest request = new()
        {
            Email = "new@example.com",
            Role = "admin"
        };

        // Act
        CreateInvitationCommand result = request.ToCommand();

        // Assert
        result.Email.Should().Be("new@example.com");
        result.Role.Should().Be("admin");
    }

    [Fact]
    public void ToCommand_WhenUpdateInvitationRequest_ReturnsUpdateInvitationCommand()
    {
        // Arrange
        UpdateInvitationRequest request = new() { Role = "superadmin" };

        // Act
        UpdateInvitationCommand result = request.ToCommand();

        // Assert
        result.Role.Should().Be("superadmin");
    }
}
