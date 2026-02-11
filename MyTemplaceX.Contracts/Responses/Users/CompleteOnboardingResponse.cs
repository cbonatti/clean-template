using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class CompleteOnboardingResponse
{
    public string Redirect { get; set; } = string.Empty;
}
