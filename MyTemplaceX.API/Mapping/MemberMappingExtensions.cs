using MyTemplaceX.Application.Memberships.Queries.GetOrganizationMember;
using MyTemplaceX.Contracts.Responses.Members;

namespace MyTemplaceX.API.Mapping;

public static class MemberMappingExtensions
{
    public static MemberResponse ToMemberResponse(this MemberUser member)
    {
        if (member == null)
        {
            return new MemberResponse();
        }

        return new MemberResponse
        {
            Id = member.Id,
            Image = member.Image,
            Name = member.Name,
            Email = member.Email,
            Role = member.Role,
            IsOwner = member.IsOwner,
            DateAdded = member.DateAdded,
            LastLogin = member.LastLogin
        };
    }
}
