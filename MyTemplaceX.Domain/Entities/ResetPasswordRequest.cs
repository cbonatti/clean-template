namespace MyTemplaceX.Domain.Entities;

public class ResetPasswordRequest
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime Expires { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
