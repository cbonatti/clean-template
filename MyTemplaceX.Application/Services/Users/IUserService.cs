using MyTemplaceX.Application.Users.Commands.ChangePassword;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Application.Users.Commands.UpdateNotificationPreferences;
using MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;
using MyTemplaceX.Application.Users.Queries.GetPersonalDetails;

namespace MyTemplaceX.Application.Services.Users;

public interface IUserService
{
    Task<PersonalDetail> GetPersonalDetailsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<PersonalDetail> UpdatePersonalDetailsAsync(Guid userId, UpdatePersonalDetailsCommand command, CancellationToken cancellationToken = default);
    Task UpdateUserImageAsync(Guid userId, string? imageUrl, CancellationToken cancellationToken = default);
    Task<NotificationPreferences> GetNotificationPreferencesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<NotificationPreferences> UpdateNotificationPreferencesAsync(Guid userId, UpdateNotificationPreferencesCommand command, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordCommand command, CancellationToken cancellationToken = default);
    Task<bool> IsEmailAvailableAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task DeleteAccountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<string> CompleteOnboardingAsync(Guid userId, CompleteOnboardingCommand command, CancellationToken cancellationToken = default);
}
