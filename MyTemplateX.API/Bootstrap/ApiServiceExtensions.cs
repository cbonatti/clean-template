using Dapper;
using MyTemplateX.API.Helpers;
using MyTemplateX.API.Services;
using MyTemplateX.Application.Abstractions.Auth;
using MyTemplateX.Application.Abstractions.Blob;
using MyTemplateX.Application.Abstractions.Caching;
using MyTemplateX.Application.Abstractions.Persistence;
using MyTemplateX.Application.Abstractions.Security;
using MyTemplateX.Application.Services.Auths;
using MyTemplateX.Application.Services.Auths.Helpers;
using MyTemplateX.Application.Services.Invitations;
using MyTemplateX.Application.Services.Organizations;
using MyTemplateX.Application.Services.Users;
using MyTemplateX.Application.Services.Users.Helpers;
using MyTemplateX.Infrastructure.Auth;
using MyTemplateX.Infrastructure.AzureBlob;
using MyTemplateX.Infrastructure.AzureBlob.Client;
using MyTemplateX.Infrastructure.AzureBlob.Client.Interfaces;
using MyTemplateX.Infrastructure.Caching;
using MyTemplateX.Infrastructure.Caching.Membership;
using MyTemplateX.Infrastructure.Caching.Organizations;
using MyTemplateX.Infrastructure.Caching.UserProfile;
using MyTemplateX.Infrastructure.Persistence.Dapper;
using MyTemplateX.Infrastructure.Persistence.Dapper.Interfaces;
using MyTemplateX.Infrastructure.Persistence.Repositories;
using MyTemplateX.Infrastructure.Persistence.UnitOfWork;

namespace MyTemplateX.API.Bootstrap
{
    public static class ApiServiceExtensions
    {
        public static IServiceCollection AddApiServices(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<IUserContext, UserContext>();

            // Register Repositories
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<OrganizationRepository>();
            services.AddScoped<IOrganizationCacheService, OrganizationCacheService>();
            services.AddScoped<IOrganizationRepository>(sp => new CachedOrganizationRepository(sp.GetRequiredService<OrganizationRepository>(), sp.GetRequiredService<IOrganizationCacheService>(), sp.GetRequiredService<MembershipRepository>()));
            services.AddScoped<MembershipRepository>();
            services.AddScoped<IMembershipCacheService, MembershipCacheService>();
            services.AddScoped<IMembershipRepository>(sp => new CachedMembershipRepository(sp.GetRequiredService<MembershipRepository>(), sp.GetRequiredService<IMembershipCacheService>()));
            services.AddScoped<IAuthorizationChecker, AuthorizationChecker>();
            services.AddScoped<IJwtTokenValidator, JwtTokenValidator>();
            services.AddScoped<IAuthRepository, AuthRepository>();
            services.AddScoped<IInvitationRepository, InvitationRepository>();

            // Register Services
            services.AddScoped<IRequestCache, RequestCache>();
            services.AddScoped<IUserProfileCache, UserProfileCacheService>();
            services.AddSingleton<IBlobServiceClientFactory, AzureBlobServiceClientFactory>();
            services.AddSingleton<IBlobStorageService, BlobStorageService>();
            services.AddScoped<IOrganizationService, OrganizationService>();
            services.AddScoped<IInvitationAcceptanceService, InvitationAcceptanceService>();
            services.AddScoped<IInvitationService, InvitationService>();
            services.AddScoped(sp => new AuthLinkBuilder(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthOptions>>().Value));
            services.AddScoped<IEmailVerificationService, EmailVerificationService>();
            services.AddScoped<IPasswordResetService, PasswordResetService>();
            services.AddScoped<IEmailChangeService, EmailChangeService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<AccountDeletionHelper>();
            services.AddScoped<IOnboardingService, OnboardingService>();
            services.AddScoped<IUserService, UserService>();

            // Register Dapper TypeHandlers for JSON columns
            SqlMapper.AddTypeHandler(new JsonElementTypeHandler());

            services.AddScoped<IDapperQueryExecutor, DapperQueryExecutor>();

            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUser, HttpCurrentUser>();

            services.AddScoped<IUnitOfWork, EfUnitOfWork>();

            return services;
        }
    }
}
