using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;

namespace MyTemplaceX.Application.Services.Users;

public interface IOnboardingService
{
    Task<string> CompleteOnboardingAsync(
        Guid userId,
        CompleteOnboardingCommand command,
        CancellationToken cancellationToken = default);
}
