namespace MyTemplaceX.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string? Email { get; set; }
    public DateTime? EmailVerified { get; set; }
    public string? Password { get; set; }
    public DateTime? LastLogin { get; set; }
    public string Locale { get; set; } = "en-US";
    public bool CompletedOnboarding { get; set; }
    public bool EnabledContactsNotifications { get; set; }
    public bool EnabledInboxNotifications { get; set; }
    public bool EnabledNewsletter { get; set; }
    public bool EnabledProductUpdates { get; set; }
    public bool EnabledWeeklySummary { get; set; }
    public bool EnabledTaskAssignedToMe { get; set; }
    public bool EnabledTaskAssignedToGroup { get; set; }
    public string? Image { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

