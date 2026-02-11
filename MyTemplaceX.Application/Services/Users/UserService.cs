using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Caching;
using MyTemplaceX.Application.Abstractions.Encryptions;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Application.Services.Users.Helpers;
using MyTemplaceX.Application.Users.Commands.ChangePassword;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;
using MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MyTemplaceX.Application.Services.Users;

/// <summary>Maximum size in bytes for user profile image (used in multipart upload).</summary>
public static class UserProfileImageLimits
{
    public const int MaxBytes = 102400; // 100 KB
    public const int MaxUrlLength = 2048;

    /// <summary>Validates that the image value is a blob reference (container:blobName) or null. Rejects base64 and full URLs.</summary>
    public static void ValidateImageReferenceOrNull(string? image)
    {
        if (string.IsNullOrEmpty(image))
        {
            return;
        }

        if (image.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Base64 or data URL is not accepted. Use the avatar upload endpoint and pass the returned reference.");
        }

        if (image.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || image.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Store only blob reference (from avatar upload), not full URL.");
        }

        if (!BlobReference.TryParse(image, out _, out _))
        {
            throw new ArgumentException("Image must be a blob reference (container:blobName) from the avatar upload endpoint or null.");
        }

        if (image.Length > MaxUrlLength)
        {
            throw new ArgumentException($"Image reference must not exceed {MaxUrlLength} characters.");
        }
    }
}

public class UserService(
    IUserRepository userRepository,
    IAuthRepository authRepository,
    IUserProfileCache userProfileCache,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IOptions<AuthOptions> authOptions,
    ILogger<UserService> logger,
    AccountDeletionHelper accountDeletionHelper,
    IOnboardingService onboardingService,
    IBlobStorageService blobStorageService) : IUserService
{
    private readonly AuthOptions authOptions = authOptions.Value;

    public async Task<PersonalDetail> GetPersonalDetailsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        PersonalDetail? cached = await userProfileCache.GetAsync(userId, cancellationToken);
        if (cached != null)
        {
            return cached;
        }

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        var detail = new PersonalDetail(user.Id, user.Image, user.Name, user.Phone, user.Email);
        await userProfileCache.SetAsync(userId, detail, cancellationToken);
        return detail;
    }

    public async Task<PersonalDetail> UpdatePersonalDetailsAsync(
        Guid userId,
        UpdatePersonalDetailsCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        user.Name = command.Name;
        user.Phone = command.Phone;

        UserProfileImageLimits.ValidateImageReferenceOrNull(command.Image);
        string? oldImageUrl = user.Image;
        user.Image = command.Image;
        if (oldImageUrl != null && command.Image == null)
        {
            try
            {
                _ = await blobStorageService.DeleteFileAsync(oldImageUrl, cancellationToken);
            }
            catch
            {
                // Best-effort delete; ignore if blob is external or already gone
            }
        }

        User updatedUser = await userRepository.UpdateUserAsync(user, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        await userProfileCache.InvalidateAsync(userId, cancellationToken);

        return new PersonalDetail(updatedUser.Id, updatedUser.Image, updatedUser.Name, updatedUser.Phone, updatedUser.Email);
    }

    public async Task UpdateUserImageAsync(Guid userId, string? imageUrl, CancellationToken cancellationToken = default)
    {
        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        user.Image = imageUrl;
        await userRepository.UpdateUserAsync(user, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        await userProfileCache.InvalidateAsync(userId, cancellationToken);
    }

    public async Task<NotificationPreferences> GetNotificationPreferencesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        return new NotificationPreferences(user.EnabledTaskAssignedToMe, user.EnabledTaskAssignedToGroup);
    }

    public async Task<NotificationPreferences> UpdateNotificationPreferencesAsync(
        Guid userId,
        UpdateNotificationPreferencesCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        user.EnabledTaskAssignedToMe = command.EnabledTaskAssignedToMe;
        user.EnabledTaskAssignedToGroup = command.EnabledTaskAssignedToGroup;

        await userRepository.UpdateUserAsync(user, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        return new NotificationPreferences(command.EnabledTaskAssignedToMe, command.EnabledTaskAssignedToGroup);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.NewPassword);

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        // Verificar senha atual se o usuário já tem uma senha
        if (!string.IsNullOrEmpty(user.Password) && !string.IsNullOrWhiteSpace(command.CurrentPassword))
        {
            bool passwordsMatch = passwordHasher.Verify(command.CurrentPassword, user.Password);
            if (!passwordsMatch)
            {
                throw new ArgumentException("Current password is not correct.");
            }
        }

        // Verificar se a nova senha é diferente da atual
        if (!string.IsNullOrEmpty(user.Password) && !string.IsNullOrWhiteSpace(command.CurrentPassword))
        {
            bool samePassword = passwordHasher.Verify(command.NewPassword, user.Password);
            if (samePassword)
            {
                throw new ArgumentException("New password matches your old password. Please choose a different password.");
            }
        }

        PasswordValidator.Validate(command.NewPassword, authOptions.MinimumPasswordLength);

        string hashedPassword = passwordHasher.Hash(command.NewPassword, authOptions.BcryptSaltLength);
        await userRepository.UpdateUserPasswordAsync(userId, hashedPassword, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }

    public async Task<bool> IsEmailAvailableAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return await userRepository.IsEmailAvailableAsync(email, excludeUserId, cancellationToken);
    }

    public async Task DeleteAccountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        bool isOwner = await authRepository.IsUserOwnerOfAnyOrganizationAsync(userId, cancellationToken);
        if (isOwner)
        {
            throw new InvalidOperationException("Cannot delete account while owning an organization");
        }

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        await accountDeletionHelper.DeleteAccountAsync(userId, user.Email, cancellationToken);
    }

    public async Task<string> CompleteOnboardingAsync(
        Guid userId,
        CompleteOnboardingCommand command,
        CancellationToken cancellationToken = default)
    {
        return await onboardingService.CompleteOnboardingAsync(userId, command, cancellationToken);
    }
}
