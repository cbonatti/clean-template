namespace MyTemplaceX.Application.Users.Queries.GetPersonalDetails
{
    public sealed record PersonalDetail(
        Guid Id,
        string? Image,
        string Name,
        string? Phone,
        string? Email
    );
}
