using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using Moq;

namespace MyTemplaceX.Application.Tests.Services.Auths;

public class AuthorizationServiceTests
{
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly AuthorizationChecker _sut;

    public AuthorizationServiceTests()
    {
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _sut = new AuthorizationChecker(_mockMembershipRepository.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_WhenRepositoryIsNull_ThrowsArgumentNullException()
    {
        Action act = () => _ = new AuthorizationChecker(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region IsSuperAdminAsync Tests

    [Fact]
    public async Task IsSuperAdminAsync_WhenUserIsSuperAdmin_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        bool result = await _sut.IsSuperAdminAsync(userId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsSuperAdminAsync_WhenUserIsNotSuperAdmin_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsSuperAdminAsync(userId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsSuperAdminAsync_WhenUserHasNoMembership_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsSuperAdminAsync(userId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region IsAdminOrSuperAdminAsync Tests

    [Fact]
    public async Task IsAdminOrSuperAdminAsync_WhenUserIsSuperAdmin_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        bool result = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsAdminOrSuperAdminAsync_WhenUserIsAdminOfOrg_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsAdminAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        bool result = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsAdminOrSuperAdminAsync_WhenUserIsAdminOfDifferentOrg_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsAdminAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsAdminOrSuperAdminAsync_WhenUserIsMemberOnly_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsAdminAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsAdminOrSuperAdminAsync_WhenUserHasNoMembership_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsAdminAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region IsMemberOrSuperAdminAsync Tests

    [Fact]
    public async Task IsMemberOrSuperAdminAsync_WhenUserIsSuperAdmin_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        bool result = await _sut.IsMemberOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsMemberOrSuperAdminAsync_WhenUserIsMemberOfOrg_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        bool result = await _sut.IsMemberOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsMemberOrSuperAdminAsync_WhenUserIsMemberOfDifferentOrg_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsMemberOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsMemberOrSuperAdminAsync_WhenUserHasNoMembership_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool result = await _sut.IsMemberOrSuperAdminAsync(userId, organizationId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Handle missing permissions

    [Fact]
    public async Task WhenUserHasMissingPermissions_IsAdminOrSuperAdminAndMemberOrSuperAdminReturnFalse()
    {
        // Arrange — user is not super admin, not admin, not member of org
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        _mockMembershipRepository
            .Setup(r => r.IsSuperAdminAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsAdminAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _mockMembershipRepository
            .Setup(r => r.IsUserMemberOfOrganizationAsync(userId, organizationId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        bool adminResult = await _sut.IsAdminOrSuperAdminAsync(userId, organizationId);
        bool memberResult = await _sut.IsMemberOrSuperAdminAsync(userId, organizationId);

        // Assert
        adminResult.Should().BeFalse();
        memberResult.Should().BeFalse();
    }

    #endregion
}
