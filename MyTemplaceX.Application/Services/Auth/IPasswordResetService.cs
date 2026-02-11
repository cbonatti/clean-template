namespace MyTemplaceX.Application.Services.Auths;

public interface IPasswordResetService
{
    Task SendPasswordResetInstructionsAsync(string email, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(Guid requestId, string newPassword, CancellationToken cancellationToken = default);
}
