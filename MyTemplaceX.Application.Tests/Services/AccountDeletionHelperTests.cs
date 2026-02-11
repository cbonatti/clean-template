using FluentAssertions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Users.Helpers;
using Moq;

namespace MyTemplaceX.Application.Tests.Services;

public class AccountDeletionHelperTests
{
    private readonly Mock<IAuthRepository> _mockAuthRepository;
    private readonly Mock<IUserRepository> _mockUserRepository;
    private readonly Mock<IInvitationRepository> _mockInvitationRepository;
    private readonly Mock<IMembershipRepository> _mockMembershipRepository;
    private readonly Mock<IUnitOfWork> _mockUnitOfWork;
    private readonly AccountDeletionHelper _helper;

    public AccountDeletionHelperTests()
    {
        _mockAuthRepository = new Mock<IAuthRepository>();
        _mockUserRepository = new Mock<IUserRepository>();
        _mockInvitationRepository = new Mock<IInvitationRepository>();
        _mockMembershipRepository = new Mock<IMembershipRepository>();
        _mockUnitOfWork = new Mock<IUnitOfWork>();

        _mockUnitOfWork
            .Setup(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>(async (action, _) => await action());

        _helper = new AccountDeletionHelper(
            _mockAuthRepository.Object,
            _mockUserRepository.Object,
            _mockInvitationRepository.Object,
            _mockMembershipRepository.Object,
            _mockUnitOfWork.Object);
    }

    [Fact]
    public async Task DeleteAccountAsync_ExecutesAllDeletionsInTransaction()
    {
        Guid userId = Guid.NewGuid();
        string userEmail = "user@test.com";

        await _helper.DeleteAccountAsync(userId, userEmail);

        _mockUnitOfWork.Verify(u => u.ExecuteAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteUserSessionsAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteVerificationTokenAsync(userEmail, It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteResetPasswordRequestAsync(userEmail, It.IsAny<CancellationToken>()), Times.Once);
        _mockAuthRepository.Verify(r => r.DeleteChangeEmailRequestAsync(userEmail, It.IsAny<CancellationToken>()), Times.Once);
        _mockInvitationRepository.Verify(r => r.DeleteInvitationsByEmailAsync(userEmail, It.IsAny<CancellationToken>()), Times.Once);
        _mockMembershipRepository.Verify(r => r.DeleteUserMembershipsAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _mockUserRepository.Verify(r => r.DeleteUserAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAccountAsync_WhenUserEmailIsNull_SkipsEmailBasedDeletions()
    {
        Guid userId = Guid.NewGuid();

        await _helper.DeleteAccountAsync(userId, null);

        _mockAuthRepository.Verify(r => r.DeleteVerificationTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockAuthRepository.Verify(r => r.DeleteResetPasswordRequestAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockAuthRepository.Verify(r => r.DeleteChangeEmailRequestAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockInvitationRepository.Verify(r => r.DeleteInvitationsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockAuthRepository.Verify(r => r.DeleteUserSessionsAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _mockMembershipRepository.Verify(r => r.DeleteUserMembershipsAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
        _mockUserRepository.Verify(r => r.DeleteUserAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAccountAsync_WhenUserEmailIsEmpty_SkipsEmailBasedDeletions()
    {
        Guid userId = Guid.NewGuid();

        await _helper.DeleteAccountAsync(userId, "   ");

        _mockAuthRepository.Verify(r => r.DeleteVerificationTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockInvitationRepository.Verify(r => r.DeleteInvitationsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
