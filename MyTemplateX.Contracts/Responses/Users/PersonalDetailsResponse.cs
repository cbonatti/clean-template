using System.Diagnostics.CodeAnalysis;

namespace MyTemplateX.Contracts.Responses.Users;

[ExcludeFromCodeCoverage]
public class PersonalDetailsResponse
{
    public Guid Id { get; set; }
    public string? Image { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
