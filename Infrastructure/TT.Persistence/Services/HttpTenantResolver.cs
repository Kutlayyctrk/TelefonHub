using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TT.Application.Services;
using TT.Domain.Constants;

namespace TT.Persistence.Services
{
    public class HttpTenantResolver : ITenantResolver
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpTenantResolver(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int GetCurrentTenantId()
        {
            ClaimsPrincipal? user = _httpContextAccessor.HttpContext?.User;

            if (user?.Identity is not { IsAuthenticated: true })
                return 0;

            // SuperAdmin impersonation: if impersonating a tenant, use that tenant's ID
            if (user.IsInRole(RoleConstants.SuperAdmin))
            {
                Claim? impersonatedClaim = user.FindFirst(ClaimConstants.ImpersonatedTenantId);
                if (impersonatedClaim != null && int.TryParse(impersonatedClaim.Value, out int impersonatedTenantId) && impersonatedTenantId > 0)
                    return impersonatedTenantId;

                return 0;
            }

            Claim? claim = user.FindFirst(ClaimConstants.TenantId);

            if (claim == null)
            {
                throw new UnauthorizedAccessException("TenantId claim is missing.");
            }

            return int.Parse(claim.Value);
        }
    }
}
