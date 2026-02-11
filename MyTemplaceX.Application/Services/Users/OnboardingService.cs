using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Invitations.Commands.CreateInvitation;
using MyTemplaceX.Application.Organizations.Commands.CreateOrganization;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Application.Users.Commands.CompleteOnboarding;
using MyTemplaceX.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace MyTemplaceX.Application.Services.Users;

public class OnboardingService(
    IUserRepository userRepository,
    IOrganizationService organizationService,
    IInvitationService invitationService,
    IInvitationRepository invitationRepository,
    IMembershipRepository membershipRepository,
    IUnitOfWork unitOfWork,
    ILogger<OnboardingService> logger) : IOnboardingService
{
    public async Task<string> CompleteOnboardingAsync(
        Guid userId,
        CompleteOnboardingCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        User? user = await userRepository.GetUserByIdAsync(userId, cancellationToken);
        if (user == null)
        {
            throw new InvalidOperationException($"User with id {userId} not found");
        }

        string? userEmail = user.Email;
        if (string.IsNullOrWhiteSpace(userEmail))
        {
            throw new InvalidOperationException("User email is required for onboarding");
        }

        string normalizedEmail = userEmail.ToLowerInvariant();
        Guid? createdOrganizationId = null;

        // Handle profile step
        if (command.ActiveSteps.Contains("profile") && command.ProfileStep != null)
        {
            user.Name = command.ProfileStep.Name;
            user.Phone = command.ProfileStep.Phone;
            if (command.ProfileStep.Image != null)
            {
                UserProfileImageLimits.ValidateImageReferenceOrNull(command.ProfileStep.Image);
                user.Image = command.ProfileStep.Image;
            }
            await userRepository.UpdateUserAsync(user, cancellationToken);
            user.CompletedOnboarding = true;
            await userRepository.UpdateUserAsync(user, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }

        // Handle organization step
        if (command.ActiveSteps.Contains("organization") && command.OrganizationStep != null)
        {
            bool isSlugAvailable = await organizationService.SlugIsAvailableAsync(command.OrganizationStep.Slug, null, cancellationToken);
            if (!isSlugAvailable)
            {
                throw new InvalidOperationException($"Slug '{command.OrganizationStep.Slug}' is already taken");
            }

            CreateOrganizationCommand createOrgCommand = new(
                Guid.NewGuid(),
                command.OrganizationStep.Name,
                command.OrganizationStep.Slug,
                command.OrganizationStep.Logo
            );

            Organization organization = await organizationService.CreateOrganizationAsync(createOrgCommand, cancellationToken);
            createdOrganizationId = organization.Id;

            Membership membership = new()
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                OrganizationId = organization.Id,
                Role = "admin",
                IsOwner = true,
                CreatedAt = DateTime.UtcNow
            };
            await membershipRepository.CreateMembershipAsync(membership, cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
        }

        // Handle pending invitations step
        if (command.ActiveSteps.Contains("pending-invitations") && command.PendingInvitationsStep != null)
        {
            foreach (Guid invitationId in command.PendingInvitationsStep.InvitationIds)
            {
                Invitation? pendingInvitation = await invitationRepository.GetPendingInvitationByIdAndEmailAsync(
                    invitationId,
                    normalizedEmail,
                    cancellationToken);

                if (pendingInvitation != null)
                {
                    Membership membership = new()
                    {
                        Id = Guid.NewGuid(),
                        UserId = userId,
                        OrganizationId = pendingInvitation.OrganizationId,
                        Role = pendingInvitation.Role,
                        IsOwner = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    await membershipRepository.CreateMembershipAsync(membership, cancellationToken);
                    await invitationRepository.UpdateInvitationStatusAsync(invitationId, "accepted", cancellationToken);
                }
            }
            await unitOfWork.CommitAsync(cancellationToken);
        }

        // Handle invite team step
        if (command.ActiveSteps.Contains("invite-team") &&
            command.InviteTeamStep != null &&
            createdOrganizationId.HasValue &&
            command.OrganizationStep != null)
        {
            foreach (InvitationItemCommand invitationItem in command.InviteTeamStep.Invitations)
            {
                if (string.IsNullOrWhiteSpace(invitationItem.Email))
                {
                    continue;
                }

                try
                {
                    bool canInvite = await invitationService.CanInviteAsync(
                        invitationItem.Email,
                        createdOrganizationId.Value,
                        cancellationToken);

                    if (canInvite)
                    {
                        CreateInvitationCommand createInvCommand = new(
                            invitationItem.Email,
                            invitationItem.Role
                        );

                        await invitationService.CreateInvitationAsync(
                            createdOrganizationId.Value,
                            createInvCommand,
                            cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to create invitation for {Email}", invitationItem.Email);
                }
            }
        }

        // Determine redirect URL
        List<Guid> organizationIds = await membershipRepository.GetUserMembershipOrganizationIdsAsync(userId, cancellationToken);
        string redirect = "/dashboard/organizations";
        Guid orgToRedirect = Guid.Empty;

        if (createdOrganizationId.HasValue && command.OrganizationStep != null)
        {
            orgToRedirect = createdOrganizationId.Value;
        }
        else if (organizationIds.Count == 1)
        {
            orgToRedirect = organizationIds[0];
        }

        if (orgToRedirect != Guid.Empty)
        {
            Organization? org = await organizationService.GetOrganizationByIdAsync(orgToRedirect, cancellationToken);
            if (org != null)
            {
                redirect = $"/dashboard/organizations/{org.Slug}/home";
            }
        }

        return redirect;
    }
}
