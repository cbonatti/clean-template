using FluentAssertions;
using MyTemplaceX.Tests.Common.Helpers;
using Microsoft.EntityFrameworkCore;

namespace MyTemplaceX.Infrastructure.Tests.Repositories;

public class UserRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly UserRepository _repository;

    public UserRepositoryTests()
    {
        _context = TestDbContextHelper.CreateInMemoryContext();
        _repository = new UserRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    #region GetUserByIdAsync

    [Fact]
    public async Task GetUserByIdAsync_WhenUserExists_ReturnsUser()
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
        result.Email.Should().Be("test@example.com");
        result.Name.Should().Be("Test User");
    }

    [Fact]
    public async Task GetUserByIdAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        User? result = await _repository.GetUserByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetUserNameByIdAsync

    [Fact]
    public async Task GetUserNameByIdAsync_WhenUserExists_ReturnsUserName()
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
        string? result = await _repository.GetUserNameByIdAsync(userId);

        // Assert
        result.Should().Be("Test User");
    }

    [Fact]
    public async Task GetUserNameByIdAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        string? result = await _repository.GetUserNameByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    [Fact(Skip = "In-memory EF enforces User.Name required; cannot create user with null Name.")]
    public async Task GetUserNameByIdAsync_WhenUserNameIsNull_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = null!,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        string? result = await _repository.GetUserNameByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetUserImageUrlByIdAsync

    [Fact]
    public async Task GetUserImageUrlByIdAsync_WhenUserExists_ReturnsImageUrl()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            Image = "https://example.com/image.jpg",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        string? result = await _repository.GetUserImageUrlByIdAsync(userId);

        // Assert
        result.Should().Be("https://example.com/image.jpg");
    }

    [Fact]
    public async Task GetUserImageUrlByIdAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        string? result = await _repository.GetUserImageUrlByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetUserImageUrlByIdAsync_WhenImageIsNull_ReturnsNull()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            Image = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        string? result = await _repository.GetUserImageUrlByIdAsync(userId);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region UpdateUserAsync

    [Fact]
    public async Task UpdateUserAsync_WhenUserExists_UpdatesUser()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        DateTime originalCreatedAt = DateTime.UtcNow.AddDays(-1);
        User user = new()
        {
            Id = userId,
            Email = "original@example.com",
            Name = "Original Name",
            CreatedAt = originalCreatedAt,
            UpdatedAt = originalCreatedAt
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        user.Name = "Updated Name";
        user.Email = "updated@example.com";

        // Act
        User result = await _repository.UpdateUserAsync(user);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(userId);
        result.Name.Should().Be("Updated Name");
        result.Email.Should().Be("updated@example.com");
        result.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        User? updated = await _context.Users.FindAsync([userId]);
        updated.Should().NotBeNull();
        updated!.Name.Should().Be("Updated Name");
        updated.Email.Should().Be("updated@example.com");
        updated.CreatedAt.Should().Be(originalCreatedAt);
    }

    [Fact]
    public async Task UpdateUserAsync_UpdatesUpdatedAtTimestamp()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        DateTime originalUpdatedAt = DateTime.UtcNow.AddHours(-1);
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = originalUpdatedAt
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        await _repository.UpdateUserAsync(user);

        // Assert
        User? updated = await _context.Users.FindAsync([userId]);
        updated.Should().NotBeNull();
        updated!.UpdatedAt.Should().BeAfter(originalUpdatedAt);
    }

    #endregion

    #region UpdateUserPasswordAsync

    [Fact]
    public async Task UpdateUserPasswordAsync_WhenUserExists_UpdatesPassword()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            Password = "old_hashed_password",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        string newHashedPassword = "new_hashed_password";

        // Act
        await _repository.UpdateUserPasswordAsync(userId, newHashedPassword);

        // Assert
        User? updated = await _context.Users.FindAsync([userId]);
        updated.Should().NotBeNull();
        updated!.Password.Should().Be(newHashedPassword);
        updated.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task UpdateUserPasswordAsync_WhenUserDoesNotExist_DoesNotThrow()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        string hashedPassword = "hashed_password";

        // Act
        Func<Task> act = async () => await _repository.UpdateUserPasswordAsync(userId, hashedPassword);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task UpdateUserPasswordAsync_UpdatesUpdatedAtTimestamp()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        DateTime originalUpdatedAt = DateTime.UtcNow.AddHours(-1);
        User user = new()
        {
            Id = userId,
            Email = "test@example.com",
            Name = "Test User",
            Password = "old_password",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = originalUpdatedAt
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        await _repository.UpdateUserPasswordAsync(userId, "new_password");

        // Assert
        User? updated = await _context.Users.FindAsync([userId]);
        updated.Should().NotBeNull();
        updated!.UpdatedAt.Should().BeAfter(originalUpdatedAt);
    }

    #endregion

    #region IsEmailAvailableAsync

    [Fact]
    public async Task IsEmailAvailableAsync_WhenEmailIsAvailable_ReturnsTrue()
    {
        // Arrange
        string email = "available@example.com";

        // Act
        bool result = await _repository.IsEmailAvailableAsync(email);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsEmailAvailableAsync_WhenEmailIsTaken_ReturnsFalse()
    {
        // Arrange
        string email = "taken@example.com";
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
        bool result = await _repository.IsEmailAvailableAsync(email);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEmailAvailableAsync_IsCaseInsensitive()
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
        bool result = await _repository.IsEmailAvailableAsync("test@example.com");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEmailAvailableAsync_WhenExcludingUserId_ReturnsTrue()
    {
        // Arrange
        Guid userId = Guid.NewGuid();
        string email = "test@example.com";
        User user = new()
        {
            Id = userId,
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.IsEmailAvailableAsync(email, userId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsEmailAvailableAsync_WhenExcludingDifferentUserId_ReturnsFalse()
    {
        // Arrange
        Guid userId1 = Guid.NewGuid();
        Guid userId2 = Guid.NewGuid();
        string email = "test@example.com";
        User user = new()
        {
            Id = userId1,
            Email = email,
            Name = "Test User",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Act
        bool result = await _repository.IsEmailAvailableAsync(email, userId2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEmailAvailableAsync_WhenEmailIsNull_ThrowsException()
    {
        Func<Task> act = () => _repository.IsEmailAvailableAsync(null!);

        await act.Should().ThrowAsync<NullReferenceException>();
    }

    #endregion

    #region DeleteUserAsync

    [Fact]
    public async Task DeleteUserAsync_WhenUserExists_DeletesUser()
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
        await _repository.DeleteUserAsync(userId);
        await _context.SaveChangesAsync();

        // Assert
        User? deleted = await _context.Users.FindAsync([userId]);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUserDoesNotExist_DoesNotThrow()
    {
        // Arrange
        Guid userId = Guid.NewGuid();

        // Act
        Func<Task> act = async () => await _repository.DeleteUserAsync(userId);

        // Assert
        await act.Should().NotThrowAsync();
    }

    #endregion

    #region Database Error Handling

    [Fact]
    public async Task GetUserByIdAsync_WhenDatabaseErrorOccurs_ThrowsException()
    {
        // Arrange
        _context.Dispose(); // Dispose context to simulate database error
        UserRepository repository = new(_context);

        // Act
        Func<Task> act = async () => await repository.GetUserByIdAsync(Guid.NewGuid());

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task UpdateUserAsync_WhenDatabaseErrorOccurs_ThrowsException()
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

        _context.Dispose(); // Dispose context to simulate database error
        UserRepository repository = new(_context);

        // Act
        Func<Task> act = async () => await repository.UpdateUserAsync(user);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task UpdateUserPasswordAsync_WhenDatabaseErrorOccurs_ThrowsException()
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

        _context.Dispose(); // Dispose context to simulate database error
        UserRepository repository = new(_context);

        // Act
        Func<Task> act = async () => await repository.UpdateUserPasswordAsync(userId, "new_password");

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    [Fact]
    public async Task DeleteUserAsync_WhenDatabaseErrorOccurs_ThrowsException()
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

        _context.Dispose(); // Dispose context to simulate database error
        UserRepository repository = new(_context);

        // Act
        Func<Task> act = async () => await repository.DeleteUserAsync(userId);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
    }

    #endregion
}
