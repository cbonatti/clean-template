using Dapper;
using MyTemplaceX.API.Helpers;
using MyTemplaceX.API.Services;
using MyTemplaceX.Application.Abstractions.Auth;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Caching;
using MyTemplaceX.Application.Abstractions.Persistence;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Application.Services.Auths.Helpers;
using MyTemplaceX.Application.Services.Invitations;
using MyTemplaceX.Application.Services.Organizations;
using MyTemplaceX.Application.Services.Users;
using MyTemplaceX.Application.Services.Users.Helpers;
using MyTemplaceX.Infrastructure.Auth;
using MyTemplaceX.Infrastructure.AzureBlob;
using MyTemplaceX.Infrastructure.AzureBlob.Client;
using MyTemplaceX.Infrastructure.AzureBlob.Client.Interfaces;
using MyTemplaceX.Infrastructure.Caching;
using MyTemplaceX.Infrastructure.Caching.Membership;
using MyTemplaceX.Infrastructure.Caching.Organizations;
using MyTemplaceX.Infrastructure.Caching.UserProfile;
using MyTemplaceX.Infrastructure.Persistence.Dapper;
using MyTemplaceX.Infrastructure.Persistence.Dapper.Interfaces;
using MyTemplaceX.Infrastructure.Persistence.Repositories;
using MyTemplaceX.Infrastructure.Persistence.UnitOfWork;

namespace MyTemplaceX.API.Bootstrap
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
