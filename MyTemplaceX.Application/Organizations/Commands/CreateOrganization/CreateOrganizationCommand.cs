namespace MyTemplaceX.Application.Organizations.Commands.CreateOrganization;

public sealed record CreateOrganizationCommand(
    Guid Id,
    string Name,
    string Slug,
    string? Logo);
