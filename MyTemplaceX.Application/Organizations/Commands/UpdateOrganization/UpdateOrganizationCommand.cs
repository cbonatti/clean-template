namespace MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;

public sealed record UpdateOrganizationCommand(
    string Name,
    string? Address,
    string? Phone,
    string? Email,
    string? Website);
