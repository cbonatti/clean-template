namespace MyTemplaceX.Application.Users.Commands.UpdatePersonalDetails;

public sealed record UpdatePersonalDetailsCommand(
    string Name,
    string? Phone,
    string? Image);
