using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class CheckEmailAvailableResponse
{
    public bool IsAvailable { get; set; }
}
