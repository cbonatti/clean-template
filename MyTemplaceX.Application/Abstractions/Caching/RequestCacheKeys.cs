namespace MyTemplaceX.Application.Abstractions.Caching
{
    /// <summary>
    /// Cache key constants for request-scoped caching.
    /// </summary>
    public static class RequestCacheKeys
    {
        /// <summary>
        /// Cache key for user memberships list.
        /// </summary>
        /// <param name="userId">The user ID</param>
        public static string UserMemberships(Guid userId) => $"req:memberships:{userId}";

        /// <summary>
        /// Cache key for user organization IDs.
        /// </summary>
        /// <param name="userId">The user ID</param>
        public static string UserOrganizationIds(Guid userId) => $"req:orgIds:{userId}";

        /// <summary>
        /// Cache key for user's organizations with details.
        /// </summary>
        /// <param name="userId">The user ID</param>
        public static string UserOrganizations(Guid userId) => $"req:orgs:{userId}";

        /// <summary>
        /// Cache key for organization member count.
        /// </summary>
        /// <param name="organizationId">The organization ID</param>
        public static string OrganizationMemberCount(Guid organizationId) => $"req:memberCount:{organizationId}";

        /// <summary>
        /// Cache key for is user member of organization check.
        /// </summary>
        /// <param name="userId">The user ID</param>
        /// <param name="organizationId">The organization ID</param>
        public static string IsMember(Guid userId, Guid organizationId) => $"req:isMember:{userId}:{organizationId}";

        /// <summary>
        /// Cache key for is user super admin check.
        /// </summary>
        /// <param name="userId">The user ID</param>
        public static string IsSuperAdmin(Guid userId) => $"req:isSuperAdmin:{userId}";

        /// <summary>
        /// Cache key for is user admin check.
        /// </summary>
        /// <param name="userId">The user ID</param>
        /// <param name="organizationId">The organization ID</param>
        public static string IsAdmin(Guid userId, Guid organizationId) => $"req:isAdmin:{userId}:{organizationId}";
    }
}