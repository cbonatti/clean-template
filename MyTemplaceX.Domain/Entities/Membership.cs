namespace MyTemplaceX.Domain.Entities;

public class Membership
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "MEMBER";
    public bool IsOwner { get; set; }
    public DateTime CreatedAt { get; set; }
}

