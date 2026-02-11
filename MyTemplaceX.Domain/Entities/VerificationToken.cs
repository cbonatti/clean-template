namespace MyTemplaceX.Domain.Entities;

public class VerificationToken
{
    public string Identifier { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime Expires { get; set; }
}
