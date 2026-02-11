using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Caching;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Domain.Entities;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class OrganizationServiceTests
{
    private readonly Mock<IOrganizationRepository> _mockOrgRepo;
    private readonly Mock<IMembershipRepository> _mockMembershipRepo;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly Mock<IRequestCache> _mockRequestCache;
    private readonly Mock<IBlobStorageService> _mockBlobStorage;
    private readonly OrganizationService _service;

    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();

    public OrganizationServiceTests()
    {
        _mockOrgRepo = new Mock<IOrganizationRepository>();
        _mockMembershipRepo = new Mock<IMembershipRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();
        _mockRequestCache = new Mock<IRequestCache>();
        _mockBlobStorage = new Mock<IBlobStorageService>();

        _mockUnitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _service = new OrganizationService(
            _mockOrgRepo.Object,
            _mockMembershipRepo.Object,
            _mockUnitOfWork.Object,
            _mockRequestCache.Object,
            _mockBlobStorage.Object);
    }

    #region OrganizationLogoLimits.ValidateLogoReferenceOrNull

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ValidateLogoReferenceOrNull_NullOrEmpty__DoesNotThrow(string? logo)
    {
        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("data:image/png;base64,abc123")]
    [InlineData("DATA:image/jpeg;base64,xyz")]
    public void ValidateLogoReferenceOrNull_DataUrl__ThrowsArgumentException(string logo)
    {
        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*data URL*");
    }

    [Theory]
    [InlineData("http://example.com/logo.png")]
    [InlineData("https://example.com/logo.png")]
    [InlineData("HTTP://EXAMPLE.COM/logo.png")]
    [InlineData("HTTPS://EXAMPLE.COM/logo.png")]
    public void ValidateLogoReferenceOrNull_HttpUrl__ThrowsArgumentException(string logo)
    {
        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*blob reference*not full URL*");
    }

    [Theory]
    [InlineData("nocolon")]
    [InlineData(":blobName")]
    [InlineData("container:")]
    public void ValidateLogoReferenceOrNull_InvalidBlobReference__ThrowsArgumentException(string logo)
    {
        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        act.Should().Throw<ArgumentException>()
            .WithMessage("*blob reference*");
    }

    [Fact]
    public void ValidateLogoReferenceOrNull_ValidBlobReference__DoesNotThrow()
    {
        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull("company-logos:abc123.png");

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateLogoReferenceOrNull_ExceedsMaxLength__ThrowsArgumentException()
    {
        string logo = "company-logos:" + new string('a', OrganizationLogoLimits.MaxUrlLength);

        Action act = () => OrganizationLogoLimits.ValidateLogoReferenceOrNull(logo);

        act.Should().Throw<ArgumentException>()
            .WithMessage($"*{OrganizationLogoLimits.MaxUrlLength}*");
    }

    #endregion

    #region GetOrganizationsAsync

    [Fact]
    public async Task GetOrganizationsAsync_ReturnsListFromRepository__ReturnsList()
    {
        List<Organization> organizations = [new() { Id = Guid.NewGuid(), Name = "Org1", Slug = "org1" }];

        _mockOrgRepo
            .Setup(r => r.GetOrganizationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(organizations);

        List<Organization> result = await _service.GetOrganizationsAsync();

        result.Should().BeSameAs(organizations);
    }

    [Fact]
    public async Task GetOrganizationsAsync_WhenEmpty__ReturnsEmptyList()
    {
        _mockOrgRepo
            .Setup(r => r.GetOrganizationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        List<Organization> result = await _service.GetOrganizationsAsync();

        result.Should().BeEmpty();
    }

    #endregion

    #region GetUserOrganizationsAsync

    [Fact]
    public async Task GetUserOrganizationsAsync_UsesRequestCache__ReturnsOrganizations()
    {
        List<Organization> organizations = [new() { Id = OrgId, Name = "Cached Org", Slug = "cached" }];

        _mockRequestCache
            .Setup(c => c.GetOrSetAsync(
                It.IsAny<string>(),
                It.IsAny<Func<Task<List<Organization>>>>()))
            .ReturnsAsync(organizations);

        List<Organization> result = await _service.GetUserOrganizationsAsync(UserId);

        result.Should().BeSameAs(organizations);
        _mockRequestCache.Verify(c => c.GetOrSetAsync(
            It.Is<string>(key => key.Contains(UserId.ToString())),
            It.IsAny<Func<Task<List<Organization>>>>()), Times.Once);
    }

    [Fact]
    public async Task GetUserOrganizationsAsync_CacheInvokesFactory__DelegatesToRepository()
    {
        List<Organization> organizations = [new() { Id = OrgId, Name = "Repo Org", Slug = "repo" }];

        _mockOrgRepo
            .Setup(r => r.GetUserOrganizationsAsync(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organizations);

        _mockRequestCache
            .Setup(c => c.GetOrSetAsync(
                It.IsAny<string>(),
                It.IsAny<Func<Task<List<Organization>>>>()))
            .Returns<string, Func<Task<List<Organization>>>>((_, factory) => factory());

        List<Organization> result = await _service.GetUserOrganizationsAsync(UserId);

        result.Should().BeSameAs(organizations);
        _mockOrgRepo.Verify(r => r.GetUserOrganizationsAsync(UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region GetOrganizationByIdAsync

    [Fact]
    public async Task GetOrganizationByIdAsync_WhenExists__ReturnsOrganization()
    {
        Organization organization = new() { Id = OrgId, Name = "Test Org", Slug = "test" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);

        Organization? result = await _service.GetOrganizationByIdAsync(OrgId);

        result.Should().BeSameAs(organization);
    }

    [Fact]
    public async Task GetOrganizationByIdAsync_WhenNotExists__ReturnsNull()
    {
        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Organization?)null);

        Organization? result = await _service.GetOrganizationByIdAsync(OrgId);

        result.Should().BeNull();
    }

    #endregion

    #region GetOrganizationDetailsAsync

    [Fact]
    public async Task GetOrganizationDetailsAsync_WhenExists__ReturnsOrganization()
    {
        Organization organization = new() { Id = OrgId, Name = "Detailed Org", Slug = "detailed" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationDetailsAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);

        Organization? result = await _service.GetOrganizationDetailsAsync(OrgId);

        result.Should().BeSameAs(organization);
    }

    [Fact]
    public async Task GetOrganizationDetailsAsync_WhenNotExists__ReturnsNull()
    {
        _mockOrgRepo
            .Setup(r => r.GetOrganizationDetailsAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Organization?)null);

        Organization? result = await _service.GetOrganizationDetailsAsync(OrgId);

        result.Should().BeNull();
    }

    #endregion

    #region SlugIsAvailableAsync

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SlugIsAvailableAsync_DelegatesToRepository__ReturnsExpected(bool isAvailable)
    {
        _mockOrgRepo
            .Setup(r => r.SlugIsAvailableAsync("my-slug", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isAvailable);

        bool result = await _service.SlugIsAvailableAsync("my-slug");

        result.Should().Be(isAvailable);
    }

    [Fact]
    public async Task SlugIsAvailableAsync_WithExcludeId__PassesExcludeIdToRepository()
    {
        Guid excludeId = Guid.NewGuid();

        _mockOrgRepo
            .Setup(r => r.SlugIsAvailableAsync("my-slug", excludeId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        bool result = await _service.SlugIsAvailableAsync("my-slug", excludeId);

        result.Should().BeTrue();
        _mockOrgRepo.Verify(r => r.SlugIsAvailableAsync("my-slug", excludeId, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region CreateOrganizationAsync

    [Fact]
    public async Task CreateOrganizationAsync_WhenCommandNull__ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.CreateOrganizationAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task CreateOrganizationAsync_WithProvidedId__UsesProvidedId()
    {
        Guid providedId = Guid.NewGuid();
        CreateOrganizationCommand command = new(providedId, "My Org", "my-org", "company-logos:logo.png");
        Organization created = new() { Id = providedId, Name = "My Org", Slug = "my-org", Logo = "company-logos:logo.png" };

        _mockOrgRepo
            .Setup(r => r.CreateOrganizationAsync(
                It.Is<Organization>(o => o.Id == providedId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        Organization result = await _service.CreateOrganizationAsync(command);

        result.Should().BeSameAs(created);
        _mockOrgRepo.Verify(r => r.CreateOrganizationAsync(
            It.Is<Organization>(o =>
                o.Id == providedId &&
                o.Name == "My Org" &&
                o.Slug == "my-org" &&
                o.Logo == "company-logos:logo.png"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateOrganizationAsync_WithEmptyGuid__GeneratesNewId()
    {
        CreateOrganizationCommand command = new(Guid.Empty, "New Org", "new-org", null);
        Organization created = new() { Id = Guid.NewGuid(), Name = "New Org", Slug = "new-org" };

        _mockOrgRepo
            .Setup(r => r.CreateOrganizationAsync(
                It.Is<Organization>(o => o.Id != Guid.Empty),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        Organization result = await _service.CreateOrganizationAsync(command);

        result.Should().BeSameAs(created);
        _mockOrgRepo.Verify(r => r.CreateOrganizationAsync(
            It.Is<Organization>(o => o.Id != Guid.Empty),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateOrganizationAsync_WithNullLogo__CreatesSuccessfully()
    {
        Guid id = Guid.NewGuid();
        CreateOrganizationCommand command = new(id, "Org", "org", null);
        Organization created = new() { Id = id, Name = "Org", Slug = "org" };

        _mockOrgRepo
            .Setup(r => r.CreateOrganizationAsync(It.IsAny<Organization>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        Organization result = await _service.CreateOrganizationAsync(command);

        result.Should().BeSameAs(created);
    }

    [Fact]
    public async Task CreateOrganizationAsync_WithInvalidLogo__ThrowsArgumentException()
    {
        CreateOrganizationCommand command = new(Guid.NewGuid(), "Org", "org", "https://evil.com/logo.png");

        Func<Task> act = async () => await _service.CreateOrganizationAsync(command);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateOrganizationAsync_CommitsAfterCreate__VerifiesOrder()
    {
        Guid id = Guid.NewGuid();
        CreateOrganizationCommand command = new(id, "Org", "org", "company-logos:logo.png");
        Organization created = new() { Id = id, Name = "Org", Slug = "org" };
        List<string> callOrder = [];

        _mockOrgRepo
            .Setup(r => r.CreateOrganizationAsync(It.IsAny<Organization>(), It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Create"))
            .ReturnsAsync(created);

        _mockUnitOfWork
            .Setup(u => u.CommitAsync(It.IsAny<CancellationToken>()))
            .Callback(() => callOrder.Add("Commit"))
            .Returns(Task.CompletedTask);

        await _service.CreateOrganizationAsync(command);

        callOrder.Should().ContainInOrder("Create", "Commit");
    }

    #endregion

    #region UpdateOrganizationAsync

    [Fact]
    public async Task UpdateOrganizationAsync_WhenCommandNull__ThrowsArgumentNullException()
    {
        Func<Task> act = async () => await _service.UpdateOrganizationAsync(OrgId, null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task UpdateOrganizationAsync_WhenValid__UpdatesAndCommits()
    {
        UpdateOrganizationCommand command = new("Updated Name", "123 Street", "+55999", "org@test.com", "https://org.com");
        Organization updated = new()
        {
            Id = OrgId, Name = "Updated Name", Address = "123 Street",
            Phone = "+55999", Email = "org@test.com", Website = "https://org.com"
        };

        _mockOrgRepo
            .Setup(r => r.UpdateOrganizationAsync(OrgId, It.IsAny<Organization>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updated);

        Organization result = await _service.UpdateOrganizationAsync(OrgId, command);

        result.Should().BeSameAs(updated);
        _mockOrgRepo.Verify(r => r.UpdateOrganizationAsync(
            OrgId,
            It.Is<Organization>(o =>
                o.Name == "Updated Name" &&
                o.Address == "123 Street" &&
                o.Phone == "+55999" &&
                o.Email == "org@test.com" &&
                o.Website == "https://org.com"),
            It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrganizationAsync_WithNullOptionalFields__PassesNulls()
    {
        UpdateOrganizationCommand command = new("Name", null, null, null, null);
        Organization updated = new() { Id = OrgId, Name = "Name" };

        _mockOrgRepo
            .Setup(r => r.UpdateOrganizationAsync(OrgId, It.IsAny<Organization>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updated);

        Organization result = await _service.UpdateOrganizationAsync(OrgId, command);

        result.Should().BeSameAs(updated);
        _mockOrgRepo.Verify(r => r.UpdateOrganizationAsync(
            OrgId,
            It.Is<Organization>(o =>
                o.Address == null &&
                o.Phone == null &&
                o.Email == null &&
                o.Website == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region UpdateOrganizationSlugAsync

    [Fact]
    public async Task UpdateOrganizationSlugAsync_WhenCalled__UpdatesSlugAndCommits()
    {
        await _service.UpdateOrganizationSlugAsync(OrgId, "new-slug");

        _mockOrgRepo.Verify(r => r.UpdateOrganizationSlugAsync(OrgId, "new-slug", It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region DeleteOrganizationAsync

    [Fact]
    public async Task DeleteOrganizationAsync_WhenCalled__DeletesAndCommits()
    {
        await _service.DeleteOrganizationAsync(OrgId);

        _mockOrgRepo.Verify(r => r.DeleteOrganizationAsync(OrgId, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region GetOrganizationLogoAsync

    [Fact]
    public async Task GetOrganizationLogoAsync_WhenOrgExistsWithLogo__ReturnsLogo()
    {
        Organization organization = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = "company-logos:logo.png" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);

        string? result = await _service.GetOrganizationLogoAsync(OrgId);

        result.Should().Be("company-logos:logo.png");
    }

    [Fact]
    public async Task GetOrganizationLogoAsync_WhenOrgExistsWithoutLogo__ReturnsNull()
    {
        Organization organization = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = null };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(organization);

        string? result = await _service.GetOrganizationLogoAsync(OrgId);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetOrganizationLogoAsync_WhenOrgNotFound__ReturnsNull()
    {
        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Organization?)null);

        string? result = await _service.GetOrganizationLogoAsync(OrgId);

        result.Should().BeNull();
    }

    #endregion

    #region UpdateOrganizationLogoAsync

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WhenOrgNotFound__ThrowsInvalidOperationException()
    {
        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Organization?)null);

        Func<Task> act = async () => await _service.UpdateOrganizationLogoAsync(OrgId, "company-logos:new.png");

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Organization not found");
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WithInvalidLogo__ThrowsArgumentException()
    {
        Func<Task> act = async () => await _service.UpdateOrganizationLogoAsync(OrgId, "https://evil.com/logo.png");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WithValidLogo__UpdatesAndCommits()
    {
        Organization org = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = null };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        await _service.UpdateOrganizationLogoAsync(OrgId, "company-logos:new.png");

        _mockOrgRepo.Verify(r => r.UpdateOrganizationLogoAsync(OrgId, "company-logos:new.png", It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        _mockBlobStorage.Verify(b => b.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WithNullLogoAndOldLogoExists__DeletesOldBlobAndCommits()
    {
        Organization org = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = "company-logos:old.png" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);
        _mockBlobStorage
            .Setup(b => b.DeleteFileAsync("company-logos:old.png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.UpdateOrganizationLogoAsync(OrgId, null);

        _mockBlobStorage.Verify(b => b.DeleteFileAsync("company-logos:old.png", It.IsAny<CancellationToken>()), Times.Once);
        _mockOrgRepo.Verify(r => r.UpdateOrganizationLogoAsync(OrgId, null, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WithNullLogoAndNoOldLogo__DoesNotDeleteBlob()
    {
        Organization org = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = null };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        await _service.UpdateOrganizationLogoAsync(OrgId, null);

        _mockBlobStorage.Verify(b => b.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockOrgRepo.Verify(r => r.UpdateOrganizationLogoAsync(OrgId, null, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_WhenBlobDeleteThrows__SwallowsExceptionAndCommits()
    {
        Organization org = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = "company-logos:old.png" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);
        _mockBlobStorage
            .Setup(b => b.DeleteFileAsync("company-logos:old.png", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Blob not found"));

        Func<Task> act = async () => await _service.UpdateOrganizationLogoAsync(OrgId, null);

        await act.Should().NotThrowAsync();
        _mockOrgRepo.Verify(r => r.UpdateOrganizationLogoAsync(OrgId, null, It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateOrganizationLogoAsync_ReplacingLogoWithNewLogo__DoesNotDeleteOldBlob()
    {
        Organization org = new() { Id = OrgId, Name = "Org", Slug = "org", Logo = "company-logos:old.png" };

        _mockOrgRepo
            .Setup(r => r.GetOrganizationByIdAsync(OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(org);

        await _service.UpdateOrganizationLogoAsync(OrgId, "company-logos:new.png");

        _mockBlobStorage.Verify(b => b.DeleteFileAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockOrgRepo.Verify(r => r.UpdateOrganizationLogoAsync(OrgId, "company-logos:new.png", It.IsAny<CancellationToken>()), Times.Once);
        _mockUnitOfWork.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region IsUserMemberOfOrganizationAsync

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IsUserMemberOfOrganizationAsync_DelegatesToRepository__ReturnsExpected(bool isMember)
    {
        _mockMembershipRepo
            .Setup(r => r.IsUserMemberOfOrganizationAsync(UserId, OrgId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(isMember);

        bool result = await _service.IsUserMemberOfOrganizationAsync(UserId, OrgId);

        result.Should().Be(isMember);
    }

    #endregion
}
