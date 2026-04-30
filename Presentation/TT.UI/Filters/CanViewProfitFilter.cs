using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.UI.Filters
{
    public class CanViewProfitFilter : IAsyncActionFilter
    {
        private readonly AppDbContext _dbContext;

        public CanViewProfitFilter(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;

            if (user.Identity == null || !user.Identity.IsAuthenticated)
            {
                await next();
                return;
            }

            // SuperAdmin always passes
            if (user.IsInRole(RoleConstants.SuperAdmin))
            {
                await next();
                return;
            }

            var tenantRoleClaim = user.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (!int.TryParse(tenantRoleClaim, out int roleValue))
            {
                context.Result = new ForbidResult();
                return;
            }

            var userRole = (TenantRole)roleValue;

            // Only Yonetici can reach reports; check profit visibility from DB
            if (!userRole.HasFlag(TenantRole.Yonetici))
            {
                context.Result = new ForbidResult();
                return;
            }

            var tenantIdClaim = user.FindFirst(ClaimConstants.TenantId)?.Value;
            if (!int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                context.Result = new ForbidResult();
                return;
            }

            var tenantInfo = await _dbContext.Tenants
                .Where(t => t.Id == tenantId)
                .Select(t => new { t.TenantOwnerId, t.ManagerCanViewProfit })
                .FirstOrDefaultAsync();

            if (tenantInfo == null)
            {
                context.Result = new ForbidResult();
                return;
            }

            // Independent branch (no owner) ? always allowed
            if (!tenantInfo.TenantOwnerId.HasValue || tenantInfo.TenantOwnerId.Value == 0)
            {
                await next();
                return;
            }

            // TenantOwner viewing their own branch ? always allowed
            var tenantOwnerIdClaim = user.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (int.TryParse(tenantOwnerIdClaim, out int userTenantOwnerId)
                && userTenantOwnerId > 0
                && userTenantOwnerId == tenantInfo.TenantOwnerId.Value)
            {
                await next();
                return;
            }

            // Owned branch ? check the real-time flag
            if (!tenantInfo.ManagerCanViewProfit)
            {
                context.Result = new ForbidResult();
                return;
            }

            await next();
        }
    }
}
