using MyTemplateX.Application.Invitations.Commands.CreateInvitation;
using MyTemplateX.Application.Invitations.Commands.UpdateInvitation;
using MyTemplateX.Application.Invitations.Queries.GetAcceptedInvitations;
using MyTemplateX.Contracts.Requests.Invitations;
using MyTemplateX.Contracts.Responses.Invitations;
using MyTemplateX.Domain.Entities;

namespace MyTemplateX.API.Mapping;

public static class InvitationMappingExtensions
{
    // Domain.Entity -> Contracts.Response
    public static InvitationResponse ToInvitationResponse(this Invitation entity)
    {
        if (entity == null)
        {
            return new InvitationResponse();
        }
        return new InvitationResponse
        {
            Id = entity.Id,
            OrganizationId = entity.OrganizationId,
            Token = entity.Token,
            Email = entity.Email,
            Role = entity.Role,
            Status = entity.Status,
            LastSentAt = entity.LastSentAt,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            OrganizationName = null
        };
    }

    // Domain.Entity -> Contracts.Response with OrganizationName
    public static InvitationResponse ToInvitationResponse(this Invitation entity, string? organizationName)
    {
        if (entity == null)
        {
            return new InvitationResponse();
        }
        return new InvitationResponse
        {
            Id = entity.Id,
            OrganizationId = entity.OrganizationId,
            Token = entity.Token,
            Email = entity.Email,
            Role = entity.Role,
            Status = entity.Status,
            LastSentAt = entity.LastSentAt,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            OrganizationName = organizationName
        };
    }

    // Application.Query -> Contracts.Response
    public static AcceptInvitationResponse ToAcceptInvitationResponse(this InvitationAccepted query)
    {
        if (query == null)
        {
            return new AcceptInvitationResponse();
        }
        return new AcceptInvitationResponse
        {
            OrganizationSlug = query.OrganizationSlug,
            OrganizationId = query.OrganizationId,
            Role = query.Role
        };
    }

    // Contracts.Request -> Application.Command
    public static CreateInvitationCommand ToCommand(this CreateInvitationRequest request)
    {
        return new CreateInvitationCommand(
            request.Email,
            request.Role);
    }

    // Contracts.Request -> Application.Command
    public static UpdateInvitationCommand ToCommand(this UpdateInvitationRequest request)
    {
        return new UpdateInvitationCommand(
            request.Role);
    }
}
