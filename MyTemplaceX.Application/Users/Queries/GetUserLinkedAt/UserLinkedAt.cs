using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.Application.Users.Queries.GetUserLinkedAt
{
    public sealed record UserLinkedAt(
        User User,
        DateTime LinkedAt
    );
}
