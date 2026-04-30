using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Identity
{
    public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
    {
        private readonly AppDbContext _dbContext;

        public AppClaimsPrincipalFactory(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IOptions<IdentityOptions> optionsAccessor,
            AppDbContext dbContext)
            : base(userManager, roleManager, optionsAccessor)
        {
            _dbContext = dbContext;
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
        {
            ClaimsIdentity? identity = await base.GenerateClaimsAsync(user);

            int effectiveTenantId = user.TenantId ?? 0;

            identity.AddClaim(new Claim(ClaimConstants.TenantId, effectiveTenantId.ToString()));
            identity.AddClaim(new Claim(ClaimConstants.TenantRole, ((int)user.TenantRole).ToString()));
            identity.AddClaim(new Claim("FullName", user.FullName ?? ""));
            identity.AddClaim(new Claim(ClaimConstants.TenantOwnerId, user.TenantOwnerId?.ToString() ?? "0"));

            // Emit individual ClaimTypes.Role for each TenantRole flag
            foreach (TenantRole role in Enum.GetValues<TenantRole>())
            {
                if (role != TenantRole.None && user.TenantRole.HasFlag(role))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, role.ToString()));
                }
            }

            if (effectiveTenantId > 0)
            {
                var tenantInfo = await _dbContext.Tenants
                    .Where(t => t.Id == effectiveTenantId)
                    .Select(t => new { t.CompanyName, t.TenantOwnerId, t.ManagerCanViewProfit })
                    .FirstOrDefaultAsync();

                identity.AddClaim(new Claim(ClaimConstants.CompanyName, tenantInfo?.CompanyName ?? ""));

                bool canViewProfit = ResolveCanViewProfit(
                    user,
                    identity,
                    tenantInfo?.TenantOwnerId,
                    tenantInfo?.ManagerCanViewProfit ?? true);

                identity.AddClaim(new Claim(ClaimConstants.CanViewProfit, canViewProfit.ToString().ToLowerInvariant()));
            }
            else
            {
                // No tenant – SuperAdmin or TenantOwner (patron paneli)
                bool isSuperAdmin = identity.HasClaim(ClaimTypes.Role, RoleConstants.SuperAdmin);
                bool isTenantOwner = user.TenantOwnerId.HasValue && user.TenantOwnerId.Value > 0;
                bool canViewProfit = isSuperAdmin || isTenantOwner;
                identity.AddClaim(new Claim(ClaimConstants.CanViewProfit, canViewProfit.ToString().ToLowerInvariant()));
            }

            return identity;
        }

        private static bool ResolveCanViewProfit(
            ApplicationUser user,
            ClaimsIdentity identity,
            int? tenantOwnerId,
            bool managerCanViewProfit)
        {
            // SuperAdmin always sees profit
            if (identity.HasClaim(ClaimTypes.Role, RoleConstants.SuperAdmin))
                return true;

            // TenantOwner always sees profit for their branches
            if (user.TenantOwnerId.HasValue
                && user.TenantOwnerId.Value > 0
                && tenantOwnerId.HasValue
                && user.TenantOwnerId.Value == tenantOwnerId.Value)
                return true;

            bool isYonetici = user.TenantRole.HasFlag(TenantRole.Yonetici);

            if (isYonetici)
            {
                // Independent branch (no owner) ? manager always sees profit
                if (!tenantOwnerId.HasValue || tenantOwnerId.Value == 0)
                    return true;

                // Owned branch ? depends on the flag
                return managerCanViewProfit;
            }

            // All other roles ? no profit visibility
            return false;
        }
    }
}
