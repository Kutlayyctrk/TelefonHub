using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TT.Application.Services;
using TT.Domain.Constants;

namespace TT.UI.Filters
{
    public class SubscriptionCheckFilter : IAsyncActionFilter
    {
        private readonly ISubscriptionService _subscriptionService;

        public SubscriptionCheckFilter(ISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;

            if (user.Identity == null || !user.Identity.IsAuthenticated)
            {
                await next();
                return;
            }

            var controller = context.RouteData.Values["controller"]?.ToString() ?? "";
            var action = context.RouteData.Values["action"]?.ToString() ?? "";

            if (IsExcludedRoute(controller, action))
            {
                await next();
                return;
            }

            var tenantIdClaim = user.FindFirst(ClaimConstants.TenantId)?.Value;
            if (string.IsNullOrEmpty(tenantIdClaim) || !int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
            {
                await next();
                return;
            }

            bool hasAccess = await _subscriptionService.HasActiveSubscriptionAsync(tenantId);

            if (!hasAccess)
            {
                context.Result = new RedirectToActionResult("Expired", "Subscription", null);
                return;
            }

            await next();
        }

        private static bool IsExcludedRoute(string controller, string action)
        {
            return string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "Subscription", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "SuperAdmin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "Notification", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "Public", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "Legal", StringComparison.OrdinalIgnoreCase)
                || string.Equals(controller, "Landing", StringComparison.OrdinalIgnoreCase)
                || (string.Equals(controller, "Home", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(action, "Error", StringComparison.OrdinalIgnoreCase));
        }
    }
}
