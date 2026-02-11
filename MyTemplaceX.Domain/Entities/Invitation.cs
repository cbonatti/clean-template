namespace MyTemplaceX.Domain.Entities;

public class Invitation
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

    public Organization Organization { get; set; } = null!;
}
