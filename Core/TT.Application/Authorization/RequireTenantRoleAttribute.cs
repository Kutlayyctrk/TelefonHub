using Microsoft.AspNetCore.Authorization;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.Application.Authorization
{
    public class RequireTenantRoleAttribute : AuthorizeAttribute
    {
        public const string PolicyPrefix = "TenantRole_";

        public RequireTenantRoleAttribute(params TenantRole[] roles)
        {
            Policy = PolicyPrefix + string.Join(",", roles.Select(r => ((int)r).ToString()));
        }
    }

    public class TenantRoleRequirement : IAuthorizationRequirement
    {
        public TenantRole[] AllowedRoles { get; }

        public TenantRoleRequirement(TenantRole[] allowedRoles)
        {
            AllowedRoles = allowedRoles;
        }
    }

    public class TenantRoleHandler : AuthorizationHandler<TenantRoleRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TenantRoleRequirement requirement)
        {
            // SuperAdmin always passes tenant role checks
            if (context.User.IsInRole(RoleConstants.SuperAdmin))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            var tenantRoleClaim = context.User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (tenantRoleClaim != null && int.TryParse(tenantRoleClaim, out var roleValue))
            {
                var userRole = (TenantRole)roleValue;
                if (requirement.AllowedRoles.Any(r => userRole.HasFlag(r)))
                {
                    context.Succeed(requirement);
                }
            }

            return Task.CompletedTask;
        }
    }

    public class TenantRolePolicyProvider : IAuthorizationPolicyProvider
    {
        private readonly DefaultAuthorizationPolicyProvider _fallbackPolicyProvider;

        public TenantRolePolicyProvider(Microsoft.Extensions.Options.IOptions<AuthorizationOptions> options)
        {
            _fallbackPolicyProvider = new DefaultAuthorizationPolicyProvider(options);
        }

        public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            if (policyName.StartsWith(RequireTenantRoleAttribute.PolicyPrefix))
            {
                var rolesPart = policyName.Substring(RequireTenantRoleAttribute.PolicyPrefix.Length);
                var roles = rolesPart.Split(',')
                    .Select(r => (TenantRole)int.Parse(r.Trim()))
                    .ToArray();

                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new TenantRoleRequirement(roles))
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(policy);
            }

            return _fallbackPolicyProvider.GetPolicyAsync(policyName);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
            _fallbackPolicyProvider.GetDefaultPolicyAsync();

        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
            _fallbackPolicyProvider.GetFallbackPolicyAsync();
    }
}
