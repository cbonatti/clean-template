using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Organizations.Commands.UpdateOrganization;
using MyTemplaceX.Contracts.Requests.Organizations;
using MyTemplaceX.Contracts.Responses.Organizations;
using MyTemplaceX.Domain.Entities;

namespace MyTemplaceX.API.Mapping;

public static class OrganizationMappingExtensions
{
    public static OrganizationResponse ToOrganizationResponse(this Organization entity, int memberCount = 0)
    {
        if (entity == null)
        {
            return new OrganizationResponse();
        }

        return new OrganizationResponse
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Email = entity.Email,
            Phone = entity.Phone,
            Address = entity.Address,
            Website = entity.Website,
            Logo = entity.Logo,
            BillingCustomerId = entity.BillingCustomerId,
            BillingEmail = entity.BillingEmail,
            MemberCount = memberCount
        };
    }

    public static OrganizationResponse ToOrganizationResponse(this Organization entity)
    {
        return entity.ToOrganizationResponse(0);
    }

    public static OrganizationDetailsResponse ToOrganizationDetailsResponse(this Organization entity)
    {
        if (entity == null)
        {
            return new OrganizationDetailsResponse();
        }

        return new OrganizationDetailsResponse
        {
            Name = entity.Name,
            Address = entity.Address,
            Phone = entity.Phone,
            Email = entity.Email,
            Website = entity.Website
        };
    }

    public static CreateOrganizationCommand ToCommand(this CreateOrganizationRequest request)
    {
        return new CreateOrganizationCommand(
            request.Id,
            request.Name,
            request.Slug,
            request.Logo);
    }

    public static UpdateOrganizationCommand ToCommand(this UpdateOrganizationRequest request)
    {
        return new UpdateOrganizationCommand(
            request.Name,
            request.Address,
            request.Phone,
            request.Email,
            request.Website);
    }
}
