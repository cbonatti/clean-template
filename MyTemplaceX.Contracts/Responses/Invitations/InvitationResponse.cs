using System.Diagnostics.CodeAnalysis;

namespace MyTemplaceX.Contracts.Responses.Invitations;

[ExcludeFromCodeCoverage]
public class InvitationResponse
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid Token { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "MEMBER";
    public string Status { get; set; } = "pending";
    public DateTime? LastSentAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? OrganizationName { get; set; }
}
