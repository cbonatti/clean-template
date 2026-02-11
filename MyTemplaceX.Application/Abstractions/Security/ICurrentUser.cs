namespace MyTemplaceX.Application.Abstractions.Security
{
    public interface ICurrentUser
    {
        Guid? UserId { get; }
        string? UserName { get; }
        Guid? OrganizationId { get; }
    }
}
