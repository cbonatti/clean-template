using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class CheckEmailAvailableResponse
{
    public bool IsAvailable { get; set; }
}
