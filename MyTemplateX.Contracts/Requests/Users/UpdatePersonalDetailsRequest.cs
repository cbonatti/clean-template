using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Requests.Users;

[ExcludeFromCodeCoverage]
public class UpdatePersonalDetailsRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Image { get; set; }
}
