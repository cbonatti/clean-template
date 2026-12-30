using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Users;

[ExcludeFromCodeCoverage]
public class ChangePasswordRequest
{
    public string? CurrentPassword { get; set; }
    public string NewPassword { get; set; } = string.Empty;
}
