namespace MyTemplaceX.Application.Services.Auths;

public interface IEmailChangeService
{
    Task RequestEmailChangeAsync(Guid userId, string newEmail, CancellationToken cancellationToken = default);
    Task ChangeEmailAsync(Guid requestId, CancellationToken cancellationToken = default);
}
