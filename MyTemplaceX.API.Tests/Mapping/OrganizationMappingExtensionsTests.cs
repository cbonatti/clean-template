using FluentAssertions;
using MyTemplaceX.API.Mapping;
using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;
using MyTemplaceX.Contracts.Requests.Organizations;
using MyTemplaceX.Domain.Entities;
using Xunit;

namespace MyTemplaceX.API.Tests.Mapping;

public class OrganizationMappingExtensionsTests
{
    [Fact]
    public void ToOrganizationResponse_WhenValidEntity_ReturnsMappedResponse()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        Organization entity = new()
        {
            Id = id,
            Name = "Acme Corp",
            Slug = "acme-corp",
            Email = "contact@acme.com",
            Phone = "+1234567890",
            Address = "123 Main St",
            Website = "https://acme.com",
            Logo = "https://acme.com/logo.png",
            BillingCustomerId = "cus_123",
            BillingEmail = "billing@acme.com"
        };
        int memberCount = 5;

        // Act
        MyTemplaceX.Contracts.Responses.Organizations.OrganizationResponse result = entity.ToOrganizationResponse(memberCount);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(id);
        result.Name.Should().Be("Acme Corp");
        result.Slug.Should().Be("acme-corp");
        result.Email.Should().Be("contact@acme.com");
        result.Phone.Should().Be("+1234567890");
        result.Address.Should().Be("123 Main St");
        result.Website.Should().Be("https://acme.com");
        result.Logo.Should().Be("https://acme.com/logo.png");
        result.BillingCustomerId.Should().Be("cus_123");
        result.BillingEmail.Should().Be("billing@acme.com");
        result.MemberCount.Should().Be(5);
    }

    [Fact]
    public void ToOrganizationResponse_WhenEntityNull_ReturnsEmptyResponse()
    {
        // Arrange
        Organization? entity = null;

        // Act
        MyTemplaceX.Contracts.Responses.Organizations.OrganizationResponse result = entity!.ToOrganizationResponse();

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(default(Guid));
        result.Name.Should().BeNullOrEmpty();
    }

    [Fact]
    public void ToOrganizationResponse_WhenNoMemberCount_UsesZero()
    {
        // Arrange
        Organization entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "Org",
            Slug = "org"
        };

        // Act
        MyTemplaceX.Contracts.Responses.Organizations.OrganizationResponse result = entity.ToOrganizationResponse();

        // Assert
        result.MemberCount.Should().Be(0);
    }

    [Fact]
    public void ToOrganizationDetailsResponse_WhenValidEntity_ReturnsMappedResponse()
    {
        // Arrange
        Organization entity = new()
        {
            Id = Guid.NewGuid(),
            Name = "Acme",
            Slug = "acme",
            Address = "123 Main St",
            Phone = "+123",
            Email = "contact@acme.com",
            Website = "https://acme.com"
        };

        // Act
        MyTemplaceX.Contracts.Responses.Organizations.OrganizationDetailsResponse result = entity.ToOrganizationDetailsResponse();

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Acme");
        result.Address.Should().Be("123 Main St");
        result.Phone.Should().Be("+123");
        result.Email.Should().Be("contact@acme.com");
        result.Website.Should().Be("https://acme.com");
    }

    [Fact]
    public void ToOrganizationDetailsResponse_WhenEntityNull_ReturnsEmptyResponse()
    {
        // Arrange
        Organization? entity = null;

        // Act
        MyTemplaceX.Contracts.Responses.Organizations.OrganizationDetailsResponse result = entity!.ToOrganizationDetailsResponse();

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().BeNullOrEmpty();
    }

    [Fact]
    public void ToCommand_WhenCreateOrganizationRequest_ReturnsCreateOrganizationCommand()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        CreateOrganizationRequest request = new()
        {
            Id = id,
            Name = "New Org",
            Slug = "new-org",
            Logo = "https://logo.png"
        };

        // Act
        CreateOrganizationCommand result = request.ToCommand();

        // Assert
        result.Id.Should().Be(id);
        result.Name.Should().Be("New Org");
        result.Slug.Should().Be("new-org");
        result.Logo.Should().Be("https://logo.png");
    }

    [Fact]
    public void ToCommand_WhenUpdateOrganizationRequest_ReturnsUpdateOrganizationCommand()
    {
        // Arrange
        UpdateOrganizationRequest request = new()
        {
            Name = "Updated",
            Address = "456 Oak Ave",
            Phone = "+9876543210",
            Email = "new@org.com",
            Website = "https://new.org"
        };

        // Act
        UpdateOrganizationCommand result = request.ToCommand();

        // Assert
        result.Name.Should().Be("Updated");
        result.Address.Should().Be("456 Oak Ave");
        result.Phone.Should().Be("+9876543210");
        result.Email.Should().Be("new@org.com");
        result.Website.Should().Be("https://new.org");
    }
}
