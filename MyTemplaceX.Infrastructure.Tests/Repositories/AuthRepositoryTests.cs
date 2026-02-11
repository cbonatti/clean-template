using FluentAssertions;
using MyTemplaceX.Tests.Common.Helpers;
using Microsoft.EntityFrameworkCore;

namespace MyTemplaceX.Infrastructure.Tests.Repositories;

public class AuthRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly AuthRepository _repository;

    public AuthRepositoryTests()
    {
        _context = TestDbContextHelper.CreateInMemoryContext();
        _repository = new AuthRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    #region User Operations

    [Fact]
    public async Task GetUserByEmailAsync_WhenExists_ReturnsUser()
    {
        // Arrange
        string email = "test@example.com";
        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        User? result = await _repository.GetUserByEmailAsync(email);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(email);
        result.Name.Should().Be("Test User");
    }

    [Fact]
    public async Task GetUserByEmailAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        string email = "nonexistent@example.com";

        // Act
        User? result = await _repository.GetUserByEmailAsync(email);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetUserByEmailAsync_IsCaseInsensitive()
    {
        // Arrange
        string email = "Test@Example.com";
        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        User? result = await _repository.GetUserByEmailAsync("test@example.com");

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(email);
    }

    [Fact]
    public async Task GetUserByEmailAsync_WhenEmailIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.GetUserByEmailAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetUserByEmailAsync_WhenEmailIsWhitespace_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.GetUserByEmailAsync("   ");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetUserByIdAsync_WhenExists_ReturnsUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        User? result = await _repository.GetUserByIdAsync(userId);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(userId);
    }

    [Fact]
    public async Task GetUserByIdAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        User? result = await _repository.GetUserByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UserExistsByEmailAsync_WhenExists_ReturnsTrue()
    {
        // Arrange
        string email = "test@example.com";
        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.UserExistsByEmailAsync(email);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserExistsByEmailAsync_WhenNotExists_ReturnsFalse()
    {
        // Arrange
        string email = "nonexistent@example.com";

        // Act
        bool result = await _repository.UserExistsByEmailAsync(email);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task UserExistsByEmailAsync_IsCaseInsensitive()
    {
        // Arrange
        string email = "Test@Example.com";
        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.UserExistsByEmailAsync("test@example.com");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task CreateUserAsync_CreatesAndReturnsUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "new@example.com",
            Name = "New User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        User result = await _repository.CreateUserAsync(user);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(userId);

        User? saved = await _context.Users.FindAsync([userId]);
        saved.Should().NotBeNull();
        saved!.Email.Should().Be("new@example.com");
    }

    [Fact]
    public async Task CreateUserAsync_WhenUserIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.CreateUserAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task UpdateUserAsync_UpdatesUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "original@example.com",
            Name = "Original Name",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        user.Name = "Updated Name";
        user.Email = "updated@example.com";

        // Act
        await _repository.UpdateUserAsync(user);

        // Assert
        User? updated = await _context.Users.FindAsync([userId]);
        updated.Should().NotBeNull();
        updated!.Name.Should().Be("Updated Name");
        updated.Email.Should().Be("updated@example.com");
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.UpdateUserAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    #endregion

    #region Session Operations

    [Fact]
    public async Task GetSessionByTokenAsync_WhenExists_ReturnsSession()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string sessionToken = "test_session_token";
        Session session = new()
        {
            SessionToken = sessionToken,
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        // Act
        Session? result = await _repository.GetSessionByTokenAsync(sessionToken);

        // Assert
        result.Should().NotBeNull();
        result!.SessionToken.Should().Be(sessionToken);
        result.User.Should().NotBeNull();
        result.User.Id.Should().Be(userId);
    }

    [Fact]
    public async Task GetSessionByTokenAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        string sessionToken = "nonexistent_token";

        // Act
        Session? result = await _repository.GetSessionByTokenAsync(sessionToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetSessionByTokenAsync_WhenTokenIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.GetSessionByTokenAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetUserSessionsAsync_ReturnsActiveSessionsOrderedByCreatedAt()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        DateTime now = DateTime.UtcNow;
        Session activeSession1 = new()
        {
            SessionToken = "token1",
            UserId = userId,
            Expires = now.AddDays(1),
            CreatedAt = now.AddHours(-2),
            UpdatedAt = now.AddHours(-2)
        };
        Session activeSession2 = new()
        {
            SessionToken = "token2",
            UserId = userId,
            Expires = now.AddDays(1),
            CreatedAt = now.AddHours(-1),
            UpdatedAt = now.AddHours(-1)
        };
        Session expiredSession = new()
        {
            SessionToken = "token3",
            UserId = userId,
            Expires = now.AddDays(-1),
            CreatedAt = now.AddHours(-3),
            UpdatedAt = now.AddHours(-3)
        };
        _context.Sessions.AddRange(activeSession1, activeSession2, expiredSession);
        await _context.SaveChangesAsync();

        // Act
        List<Session> result = await _repository.GetUserSessionsAsync(userId);

        // Assert
        result.Should().HaveCount(2);
        result[0].SessionToken.Should().Be("token2"); // Most recent first
        result[1].SessionToken.Should().Be("token1");
    }

    [Fact]
    public async Task GetUserSessionsAsync_WhenNoSessions_ReturnsEmptyList()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        List<Session> result = await _repository.GetUserSessionsAsync(userId);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateSessionAsync_CreatesAndReturnsSession()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string sessionToken = "new_session_token";
        Session session = new()
        {
            SessionToken = sessionToken,
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        Session result = await _repository.CreateSessionAsync(session);
        await _context.SaveChangesAsync();

        // Assert
        result.Should().NotBeNull();
        result.SessionToken.Should().Be(sessionToken);

        Session? saved = await _context.Sessions.FirstOrDefaultAsync(s => s.SessionToken == sessionToken);
        saved.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateSessionAsync_WhenSessionIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.CreateSessionAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DeleteSessionAsync_WhenExists_DeletesSession()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string sessionToken = "token_to_delete";
        Session session = new()
        {
            SessionToken = sessionToken,
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Sessions.Add(session);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteSessionAsync(sessionToken);
        await _context.SaveChangesAsync();

        // Assert
        Session? deleted = await _context.Sessions.FirstOrDefaultAsync(s => s.SessionToken == sessionToken);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteSessionAsync_WhenNotExists_DoesNotThrow()
    {
        // Arrange
        string sessionToken = "nonexistent_token";

        // Act
        Func<Task> act = async () => await _repository.DeleteSessionAsync(sessionToken);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteSessionAsync_WhenTokenIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.DeleteSessionAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task DeleteUserSessionsAsync_DeletesAllUserSessions()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        Session session1 = new()
        {
            SessionToken = "token1",
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        Session session2 = new()
        {
            SessionToken = "token2",
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Sessions.AddRange(session1, session2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteUserSessionsAsync(userId);
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.Sessions.CountAsync(s => s.UserId == userId);
        count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteUserSessionsAsync_WhenNoSessions_DoesNotThrow()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        Func<Task> act = async () => await _repository.DeleteUserSessionsAsync(userId);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteExpiredSessionsAsync_DeletesOnlyExpiredSessions()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        DateTime now = DateTime.UtcNow;
        Session expiredSession = new()
        {
            SessionToken = "expired_token",
            UserId = userId,
            Expires = now.AddDays(-1),
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now.AddDays(-2)
        };
        Session activeSession = new()
        {
            SessionToken = "active_token",
            UserId = userId,
            Expires = now.AddDays(1),
            CreatedAt = now,
            UpdatedAt = now
        };
        _context.Sessions.AddRange(expiredSession, activeSession);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteExpiredSessionsAsync();
        await _context.SaveChangesAsync();

        // Assert
        Session? expired = await _context.Sessions.FirstOrDefaultAsync(s => s.SessionToken == "expired_token");
        expired.Should().BeNull();

        Session? active = await _context.Sessions.FirstOrDefaultAsync(s => s.SessionToken == "active_token");
        active.Should().NotBeNull();
    }

    #endregion

    #region VerificationToken Operations

    [Fact]
    public async Task GetVerificationTokenAsync_WhenExists_ReturnsVerificationToken()
    {
        // Arrange
        string token = "verification_token";
        VerificationToken verificationToken = new()
        {
            Identifier = "identifier",
            Token = token,
            Expires = DateTime.UtcNow.AddDays(1)
        };
        _context.VerificationTokens.Add(verificationToken);
        await _context.SaveChangesAsync();

        // Act
        VerificationToken? result = await _repository.GetVerificationTokenAsync(token);

        // Assert
        result.Should().NotBeNull();
        result!.Token.Should().Be(token);
    }

    [Fact]
    public async Task GetVerificationTokenAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        string token = "nonexistent_token";

        // Act
        VerificationToken? result = await _repository.GetVerificationTokenAsync(token);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetVerificationTokenAsync_WhenTokenIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.GetVerificationTokenAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task CreateVerificationTokenAsync_CreatesAndReturnsVerificationToken()
    {
        // Arrange
        VerificationToken token = new()
        {
            Identifier = "identifier",
            Token = "new_token",
            Expires = DateTime.UtcNow.AddDays(1)
        };

        // Act
        VerificationToken result = await _repository.CreateVerificationTokenAsync(token);
        await _context.SaveChangesAsync();

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().Be("new_token");

        VerificationToken? saved = await _context.VerificationTokens.FirstOrDefaultAsync(vt => vt.Token == "new_token");
        saved.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateVerificationTokenAsync_WhenTokenIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.CreateVerificationTokenAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DeleteVerificationTokenAsync_DeletesAllTokensForIdentifier()
    {
        // Arrange
        string identifier = "test_identifier";
        VerificationToken token1 = new()
        {
            Identifier = identifier,
            Token = "token1",
            Expires = DateTime.UtcNow.AddDays(1)
        };
        VerificationToken token2 = new()
        {
            Identifier = identifier,
            Token = "token2",
            Expires = DateTime.UtcNow.AddDays(1)
        };
        _context.VerificationTokens.AddRange(token1, token2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteVerificationTokenAsync(identifier);
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.VerificationTokens.CountAsync(vt => vt.Identifier == identifier);
        count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteVerificationTokenAsync_WhenIdentifierIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.DeleteVerificationTokenAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ExpireVerificationTokenAsync_ExpiresAllTokensForIdentifier()
    {
        // Arrange
        string identifier = "test_identifier";
        VerificationToken token1 = new()
        {
            Identifier = identifier,
            Token = "token1",
            Expires = DateTime.UtcNow.AddDays(1)
        };
        VerificationToken token2 = new()
        {
            Identifier = identifier,
            Token = "token2",
            Expires = DateTime.UtcNow.AddDays(1)
        };
        _context.VerificationTokens.AddRange(token1, token2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.ExpireVerificationTokenAsync(identifier);

        // Assert
        List<VerificationToken> tokens = await _context.VerificationTokens
            .Where(vt => vt.Identifier == identifier)
            .ToListAsync();
        tokens.Should().HaveCount(2);
        tokens.All(t => t.Expires == DateTime.MinValue).Should().BeTrue();
    }

    [Fact]
    public async Task ExpireVerificationTokenAsync_WhenIdentifierIsNull_ThrowsArgumentException()
    {
        // Act
        Func<Task> act = async () => await _repository.ExpireVerificationTokenAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    #endregion

    #region ResetPasswordRequest Operations

    [Fact]
    public async Task GetResetPasswordRequestByIdAsync_WhenExists_ReturnsResetPasswordRequest()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();
        ResetPasswordRequest request = new()
        {
            Id = requestId,
            Email = "test@example.com",
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ResetPasswordRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        ResetPasswordRequest? result = await _repository.GetResetPasswordRequestByIdAsync(requestId);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(requestId);
    }

    [Fact]
    public async Task GetResetPasswordRequestByIdAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();

        // Act
        ResetPasswordRequest? result = await _repository.GetResetPasswordRequestByIdAsync(requestId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateResetPasswordRequestAsync_CreatesAndReturnsResetPasswordRequest()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();
        ResetPasswordRequest request = new()
        {
            Id = requestId,
            Email = "test@example.com",
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        ResetPasswordRequest result = await _repository.CreateResetPasswordRequestAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(requestId);

        ResetPasswordRequest? saved = await _context.ResetPasswordRequests.FindAsync([requestId]);
        saved.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateResetPasswordRequestAsync_WhenRequestIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.CreateResetPasswordRequestAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DeleteResetPasswordRequestAsync_DeletesAllRequestsForEmail()
    {
        // Arrange
        string email = "test@example.com";
        ResetPasswordRequest request1 = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        ResetPasswordRequest request2 = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ResetPasswordRequests.AddRange(request1, request2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteResetPasswordRequestAsync(email);
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.ResetPasswordRequests
            .CountAsync(rpr => string.Equals(rpr.Email, email, StringComparison.OrdinalIgnoreCase));
        count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteResetPasswordRequestAsync_IsCaseInsensitive()
    {
        // Arrange
        string email = "Test@Example.com";
        ResetPasswordRequest request = new()
        {
            Id = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ResetPasswordRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteResetPasswordRequestAsync("test@example.com");
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.ResetPasswordRequests
            .CountAsync(rpr => string.Equals(rpr.Email, email, StringComparison.OrdinalIgnoreCase));
        count.Should().Be(0);
    }

    [Fact]
    public async Task ExpireResetPasswordRequestAsync_ExpiresRequest()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();
        ResetPasswordRequest request = new()
        {
            Id = requestId,
            Email = "test@example.com",
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ResetPasswordRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        await _repository.ExpireResetPasswordRequestAsync(requestId);

        // Assert
        ResetPasswordRequest? expired = await _context.ResetPasswordRequests.FindAsync([requestId]);
        expired.Should().NotBeNull();
        expired!.Expires.Should().BeBefore(DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task ExpireResetPasswordRequestAsync_WhenNotExists_DoesNotThrow()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();

        // Act
        Func<Task> act = async () => await _repository.ExpireResetPasswordRequestAsync(requestId);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion

    #region ChangeEmailRequest Operations

    [Fact]
    public async Task GetChangeEmailRequestByIdAsync_WhenExists_ReturnsChangeEmailRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        Guid requestId = Guid.NewGuid();
        ChangeEmailRequest request = new()
        {
            Id = requestId,
            UserId = userId,
            Email = "new@example.com",
            Expires = DateTime.UtcNow.AddDays(1),
            Valid = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ChangeEmailRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        ChangeEmailRequest? result = await _repository.GetChangeEmailRequestByIdAsync(requestId);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(requestId);
        result.User.Should().NotBeNull();
        result.User.Id.Should().Be(userId);
    }

    [Fact]
    public async Task GetChangeEmailRequestByIdAsync_WhenNotExists_ReturnsNull()
    {
        // Arrange
        Guid requestId = Guid.NewGuid();

        // Act
        ChangeEmailRequest? result = await _repository.GetChangeEmailRequestByIdAsync(requestId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateChangeEmailRequestAsync_CreatesAndReturnsChangeEmailRequest()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        Guid requestId = Guid.NewGuid();
        ChangeEmailRequest request = new()
        {
            Id = requestId,
            UserId = userId,
            Email = "new@example.com",
            Expires = DateTime.UtcNow.AddDays(1),
            Valid = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        ChangeEmailRequest result = await _repository.CreateChangeEmailRequestAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(requestId);

        ChangeEmailRequest? saved = await _context.ChangeEmailRequests.FindAsync([requestId]);
        saved.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateChangeEmailRequestAsync_WhenRequestIsNull_ThrowsArgumentNullException()
    {
        // Act
        Func<Task> act = async () => await _repository.CreateChangeEmailRequestAsync(null!);

        // Assert
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DeleteChangeEmailRequestAsync_DeletesAllRequestsForEmail()
    {
        // Arrange
        string email = "test@example.com";
        ChangeEmailRequest request1 = new()
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            Valid = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        ChangeEmailRequest request2 = new()
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            Valid = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ChangeEmailRequests.AddRange(request1, request2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteChangeEmailRequestAsync(email);
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.ChangeEmailRequests
            .CountAsync(cer => string.Equals(cer.Email, email, StringComparison.OrdinalIgnoreCase));
        count.Should().Be(0);
    }

    [Fact]
    public async Task DeleteChangeEmailRequestAsync_IsCaseInsensitive()
    {
        // Arrange
        string email = "Test@Example.com";
        ChangeEmailRequest request = new()
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Email = email,
            Expires = DateTime.UtcNow.AddDays(1),
            Valid = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.ChangeEmailRequests.Add(request);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteChangeEmailRequestAsync("test@example.com");
        await _context.SaveChangesAsync();

        // Assert
        int count = await _context.ChangeEmailRequests
            .CountAsync(cer => string.Equals(cer.Email, email, StringComparison.OrdinalIgnoreCase));
        count.Should().Be(0);
    }

    #endregion

    #region Organization Ownership

    [Fact]
    public async Task IsUserOwnerOfAnyOrganizationAsync_WhenUserIsOwner_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        Membership membership = new()
        {
            UserId = userId,
            OrganizationId = organizationId,
            IsOwner = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.Memberships.Add(membership);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.IsUserOwnerOfAnyOrganizationAsync(userId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsUserOwnerOfAnyOrganizationAsync_WhenUserIsNotOwner_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        Guid organizationId = Guid.NewGuid();
        Membership membership = new()
        {
            UserId = userId,
            OrganizationId = organizationId,
            IsOwner = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Memberships.Add(membership);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.IsUserOwnerOfAnyOrganizationAsync(userId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsUserOwnerOfAnyOrganizationAsync_WhenNoMemberships_ReturnsFalse()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        bool result = await _repository.IsUserOwnerOfAnyOrganizationAsync(userId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Constructor

    [Fact]
    public void Constructor_WhenContextIsNull_ThrowsArgumentNullException()
    {
        // Act
        Action act = () => _ = new AuthRepository(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    #endregion

    #region Database Error Handling

    [Fact]
    public async Task GetUserByEmailAsync_WhenDatabaseError_ThrowsException()
    {
        // Arrange
        ApplicationDbContext invalidContext = TestDbContextHelper.CreateInMemoryContext();
        AuthRepository invalidRepository = new(invalidContext);
        invalidContext.Dispose(); // Dispose to cause error

        string email = "test@example.com";

        // Act
        Func<Task> act = async () => await invalidRepository.GetUserByEmailAsync(email);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task CreateSessionAsync_WhenDatabaseError_ThrowsException()
    {
        // Arrange
        ApplicationDbContext invalidContext = TestDbContextHelper.CreateInMemoryContext();
        AuthRepository invalidRepository = new(invalidContext);
        invalidContext.Dispose(); // Dispose to cause error

        Guid userId = Guid.NewGuid();
        Session session = new()
        {
            SessionToken = "test_token",
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        Func<Task> act = async () => await invalidRepository.CreateSessionAsync(session);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task DeleteSessionAsync_WhenDatabaseError_ThrowsException()
    {
        // Arrange
        ApplicationDbContext invalidContext = TestDbContextHelper.CreateInMemoryContext();
        AuthRepository invalidRepository = new(invalidContext);

        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        invalidContext.Users.Add(user);

        string sessionToken = "test_token";
        Session session = new()
        {
            SessionToken = sessionToken,
            UserId = userId,
            Expires = DateTime.UtcNow.AddDays(1),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        invalidContext.Sessions.Add(session);
        await invalidContext.SaveChangesAsync();
        invalidContext.Dispose(); // Dispose to cause error

        // Act
        Func<Task> act = async () => await invalidRepository.DeleteSessionAsync(sessionToken);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task CreateUserAsync_WhenDatabaseError_ThrowsException()
    {
        // Arrange
        ApplicationDbContext invalidContext = TestDbContextHelper.CreateInMemoryContext();
        AuthRepository invalidRepository = new(invalidContext);
        invalidContext.Dispose(); // Dispose to cause error

        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Act
        Func<Task> act = async () => await invalidRepository.CreateUserAsync(user);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task UpdateUserAsync_WhenDatabaseError_ThrowsException()
    {
        // Arrange
        ApplicationDbContext invalidContext = TestDbContextHelper.CreateInMemoryContext();
        AuthRepository invalidRepository = new(invalidContext);

        User user = new()
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        invalidContext.Users.Add(user);
        await invalidContext.SaveChangesAsync();
        invalidContext.Dispose(); // Dispose to cause error

        // Act
        Func<Task> act = async () => await invalidRepository.UpdateUserAsync(user);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    #endregion
}
