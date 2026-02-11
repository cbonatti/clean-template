namespace MyTemplaceX.Domain.Entities;

public class Organization
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Website { get; set; }
    public string? Logo { get; set; }
    public string? BillingCustomerId { get; set; }
    public string? BillingEmail { get; set; }
    public string? BillingLine1 { get; set; }
    public string? BillingLine2 { get; set; }
    public string? BillingCountry { get; set; }
    public string? BillingPostalCode { get; set; }
    public string? BillingCity { get; set; }
    public string? BillingState { get; set; }
    public string? FacebookPage { get; set; }
    public string? InstagramProfile { get; set; }
    public string? LinkedInProfile { get; set; }
    public string? TikTokProfile { get; set; }
    public string? XProfile { get; set; }
    public string? YouTubeChannel { get; set; }
}

