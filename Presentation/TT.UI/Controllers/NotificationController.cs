using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TT.Application.DTOs.Notification;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? filter)
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            int? tenantId = GetTenantId();
            TenantRole? userRole = GetTenantRole();

            List<NotificationReadDto> notifications = await _notificationService.GetNotificationsForUserAsync(userId, tenantId, userRole, filter);

            ViewData["Title"] = "Bildirimler";
            ViewData["Breadcrumb"] = "Bildirimler";
            ViewData["CurrentFilter"] = filter;
            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int id, string? returnUrl)
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _notificationService.MarkAsReadAsync(id, userId);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return Ok();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead()
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            int? tenantId = GetTenantId();
            await _notificationService.MarkAllAsReadAsync(userId, tenantId);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsReadAjax()
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            int? tenantId = GetTenantId();
            await _notificationService.MarkAllAsReadAsync(userId, tenantId);
            return Ok();
        }

        [HttpGet]
        public async Task<IActionResult> GetBellData()
        {
            int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            int? tenantId = GetTenantId();
            TenantRole? userRole = GetTenantRole();
            NotificationBellDto data = await _notificationService.GetBellDataAsync(userId, tenantId, userRole);
            return Json(data);
        }

        private int? GetTenantId()
        {
            string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            if (!string.IsNullOrEmpty(tenantIdClaim) && int.TryParse(tenantIdClaim, out int tenantId) && tenantId > 0)
                return tenantId;
            return null;
        }

        private TenantRole? GetTenantRole()
        {
            string? roleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (!string.IsNullOrEmpty(roleClaim) && Enum.TryParse<TenantRole>(roleClaim, out TenantRole role))
                return role;
            return null;
        }
    }
}
