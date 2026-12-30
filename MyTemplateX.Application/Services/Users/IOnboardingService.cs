using MyTemplateX.Application.Users.Commands.CompleteOnboarding;

namespace MyTemplateX.Application.Services.Users;

public interface IOnboardingService
{
    Task<string> CompleteOnboardingAsync(
        Guid userId,
        CompleteOnboardingCommand command,
        CancellationToken cancellationToken = default);
}
