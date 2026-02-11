namespace MyTemplaceX.Infrastructure.Caching
{
    internal static class CacheKeys
    {
        public static string Workflow(Guid workflowId)
        {
            return $"workflow:{workflowId}";
        }

        public static string WorkflowUserGroups(Guid workflowId)
        {
            return $"workflow:userGroups:{workflowId}";
        }

        public static string WorkflowFields(Guid workflowId)
        {
            return $"workflow:fields:{workflowId}";
        }

        public static string UserGroupsByOrganization(Guid organizationId)
        {
            return $"userGroups:org:{organizationId}";
        }

        public static string UserGroupIdsByUser(Guid userId)
        {
            return $"userGroups:user:{userId}";
        }

        public static string UsersByGroup(Guid groupId)
        {
            return $"userGroup:users:{groupId}";
        }

        public static string IsSuperAdmin(Guid userId)
        {
            return $"isSuperAdmin:user:{userId}";
        }

        public static string UserImageUrl(Guid userId)
        {
            return $"userId:imageUrl:{userId}";
        }

        public static string IsMember(Guid userId, Guid orgId)
        {
            return $"membership:isMember:{userId}:{orgId}";
        }

        public static string UserRole(Guid userId, Guid orgId)
        {
            return $"membership:role:{userId}:{orgId}";
        }

        public static string UserOrganizations(Guid userId)
        {
            return $"membership:userOrgs:{userId}";
        }

        public static string IsMemberSuperAdmin(Guid userId)
        {
            return $"membership:isSuperAdmin:{userId}";
        }

        public static string IsAdmin(Guid userId, Guid orgId)
        {
            return $"membership:isAdmin:{userId}:{orgId}";
        }

        public static string UserProfile(Guid userId)
        {
            return $"user:profile:{userId}";
        }
    }
}