using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using TT.Application.Services;
using TT.Domain.Constants;

namespace TT.UI.Controllers
{
    [Authorize]
    public class PushNotificationController : Controller
    {
        private readonly IPushNotificationService _pushService;
        private readonly IConfiguration _configuration;

        public PushNotificationController(IPushNotificationService pushService, IConfiguration configuration)
        {
            _pushService = pushService;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult GetVapidPublicKey()
        {
            var publicKey = _configuration["VapidSettings:PublicKey"];
            if (string.IsNullOrEmpty(publicKey))
                return NotFound();

            return Json(new { publicKey });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Subscribe([FromBody] PushSubscriptionModel model)
        {
            if (model == null || string.IsNullOrEmpty(model.Endpoint))
                return BadRequest();

            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            int? tenantId = GetTenantId();

            await _pushService.SubscribeAsync(userId, tenantId, model.Endpoint, model.P256dh, model.Auth);
            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unsubscribe([FromBody] PushUnsubscribeModel model)
        {
            if (model == null || string.IsNullOrEmpty(model.Endpoint))
                return BadRequest();

            await _pushService.UnsubscribeAsync(model.Endpoint);
            return Ok();
        }

        /// <summary>
        /// Debug endpoint: send a test push to the current user
        /// Usage: POST /PushNotification/TestPush
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestPush()
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _pushService.SendPushToUserAsync(userId, "Test Bildirimi", "Push bildirimi calisiyor!");
            return Json(new { success = true, message = "Push sent to user " + userId });
        }

        private int? GetTenantId()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tenantId) && tenantId > 0)
                return tenantId;
            return null;
        }
    }

    public class PushSubscriptionModel
    {
        public string Endpoint { get; set; } = string.Empty;
        public string P256dh { get; set; } = string.Empty;
        public string Auth { get; set; } = string.Empty;
    }

    public class PushUnsubscribeModel
    {
        public string Endpoint { get; set; } = string.Empty;
    }
}
