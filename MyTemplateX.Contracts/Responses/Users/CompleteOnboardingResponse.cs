using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class CompleteOnboardingResponse
{
    public string Redirect { get; set; } = string.Empty;
}
