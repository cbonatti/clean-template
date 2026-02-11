using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Members;

[ExcludeFromCodeCoverage]
public class MemberResponse
{
    public Guid Id { get; set; }
    public string? Image { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsOwner { get; set; }
    public DateTime DateAdded { get; set; }
    public DateTime? LastLogin { get; set; }
}
