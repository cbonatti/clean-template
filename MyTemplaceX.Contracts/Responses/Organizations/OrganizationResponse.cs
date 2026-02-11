namespace MyTemplaceX.Contracts.Responses.Organizations;

public class OrganizationResponse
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
    public int MemberCount { get; set; }
}
