namespace MyTemplaceX.Contracts.Requests.Auth;

public class ResetPasswordRequest
{
    public Guid RequestId { get; set; }
    public string NewPassword { get; set; } = string.Empty;
}
