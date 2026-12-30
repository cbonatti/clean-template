using MyTemplateX.Domain.Entities;

namespace MyTemplateX.Application.Users.Queries.GetUserLinkedAt
{
    public sealed record UserLinkedAt(
        User User,
        DateTime LinkedAt
    );
}
