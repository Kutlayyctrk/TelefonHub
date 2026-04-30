using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.Support;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    public class SupportChatController : Controller
    {
        private readonly ISupportChatService _supportService;
        private readonly ILogger<SupportChatController> _logger;

        public SupportChatController(
            ISupportChatService supportService,
            ILogger<SupportChatController> logger)
        {
            _supportService = supportService;
            _logger = logger;
        }

        // ?? Tenant Taraf\u0131 ??????????????????????????????????????

        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessage([FromBody] SupportMessageSendDto dto)
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0)
                return Json(new { success = false, message = "Oturum ge\u00e7ersiz." });

            if (string.IsNullOrWhiteSpace(dto.Message))
                return Json(new { success = false, message = "Mesaj alan\u0131 bo\u015f b\u0131rak\u0131lamaz." });

            if (!await _supportService.IsConversationOwnedByUserAsync(dto.ConversationId, tenantId, userId))
                return Json(new { success = false, message = "Bu konu\u015fmaya eri\u015fim yetkiniz yok." });

            try
            {
                await _supportService.SendMessageAsync(dto.ConversationId, userId, false, dto.Message);
                return Json(new { success = true });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Mesaj g\u00f6nderilirken hata: ConversationId={ConversationId}", dto.ConversationId);
                return Json(new { success = false, message = "Bir hata olu\u015ftu." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0) return Json(new { count = 0 });

            int count = await _supportService.GetUnreadCountForTenantAsync(tenantId, userId);
            return Json(new { count });
        }

        [HttpGet]
        public async Task<IActionResult> PollMessages(int conversationId, int lastMessageId)
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0) return Json(new { messages = Array.Empty<object>() });

            if (!await _supportService.IsConversationOwnedByUserAsync(conversationId, tenantId, userId))
                return Json(new { messages = Array.Empty<object>() });

            var messages = await _supportService.GetNewMessagesAsync(conversationId, lastMessageId);

            if (messages.Count > 0)
                await _supportService.MarkConversationAsReadByTenantAsync(conversationId, tenantId, userId);

            return Json(new { messages });
        }

        // ?? Widget JSON Endpoint'leri ?????????????????????????????

        [HttpGet]
        public async Task<IActionResult> GetConversationsJson()
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0) return Json(new { conversations = Array.Empty<object>() });

            var conversations = await _supportService.GetTenantConversationsAsync(tenantId, userId);
            return Json(new { conversations });
        }

        [HttpGet]
        public async Task<IActionResult> GetChatDetailJson(int id)
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0) return Json(new { detail = (object?)null });

            var detail = await _supportService.GetConversationDetailAsync(id, tenantId, userId);
            if (detail != null)
                await _supportService.MarkConversationAsReadByTenantAsync(id, tenantId, userId);

            return Json(new { detail });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateConversationJson([FromBody] SupportConversationCreateDto dto)
        {
            int tenantId = GetCurrentTenantId();
            int userId = GetCurrentUserId();
            if (tenantId <= 0 || userId <= 0)
                return Json(new { success = false, message = "Oturum ge\u00e7ersiz." });

            if (string.IsNullOrWhiteSpace(dto.Subject) || string.IsNullOrWhiteSpace(dto.Message))
                return Json(new { success = false, message = "Konu ve mesaj alanlar\u0131 zorunludur." });

            try
            {
                int conversationId = await _supportService.CreateConversationAsync(tenantId, userId, dto);
                return Json(new { success = true, conversationId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Destek talebi olu\u015fturulurken hata: TenantId={TenantId}", tenantId);
                return Json(new { success = false, message = "Bir hata olu\u015ftu." });
            }
        }

        // ?? SuperAdmin Taraf\u0131 ?????????????????????????????????

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpGet("Admin/SupportChat")]
        public async Task<IActionResult> AdminIndex(SupportConversationStatus? status)
        {
            ViewData["Title"] = "Destek Talepleri";
            ViewData["ActiveMenu"] = "SupportChat";

            var dashboard = await _supportService.GetAdminDashboardAsync(status);
            ViewBag.StatusFilter = status;
            return View(dashboard);
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpGet("Admin/SupportChat/{id:int}")]
        public async Task<IActionResult> AdminChat(int id)
        {
            var detail = await _supportService.GetConversationDetailForAdminAsync(id);
            if (detail == null) return NotFound();

            await _supportService.MarkConversationAsReadByAdminAsync(id);

            ViewData["Title"] = $"Destek: {detail.Subject}";
            ViewData["ActiveMenu"] = "SupportChat";

            return View(detail);
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpPost("Admin/SupportChat/SendMessage")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminSendMessage([FromBody] SupportMessageSendDto dto)
        {
            int userId = GetCurrentUserId();
            if (userId <= 0)
                return Json(new { success = false, message = "Oturum ge\u00e7ersiz." });

            if (string.IsNullOrWhiteSpace(dto.Message))
                return Json(new { success = false, message = "Mesaj alan\u0131 bo\u015f b\u0131rak\u0131lamaz." });

            try
            {
                await _supportService.SendAdminMessageAsync(dto.ConversationId, userId, dto.Message);
                return Json(new { success = true });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Admin mesaj\u0131 g\u00f6nderilirken hata: ConversationId={ConversationId}", dto.ConversationId);
                return Json(new { success = false, message = "Bir hata olu\u015ftu." });
            }
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpPost("Admin/SupportChat/Close")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminClose(int conversationId)
        {
            int userId = GetCurrentUserId();
            try
            {
                await _supportService.CloseConversationAsync(conversationId, userId);
                TempData["Success"] = "Konu\u015fma kapat\u0131ld\u0131.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(AdminChat), new { id = conversationId });
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpPost("Admin/SupportChat/Reopen")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminReopen(int conversationId)
        {
            try
            {
                await _supportService.ReopenConversationAsync(conversationId);
                TempData["Success"] = "Konu\u015fma yeniden a\u00e7\u0131ld\u0131.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(AdminChat), new { id = conversationId });
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpGet("Admin/SupportChat/GetUnreadCount")]
        public async Task<IActionResult> AdminGetUnreadCount()
        {
            int count = await _supportService.GetUnreadCountForAdminAsync();
            return Json(new { count });
        }

        [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
        [HttpGet("Admin/SupportChat/PollMessages")]
        public async Task<IActionResult> AdminPollMessages(int conversationId, int lastMessageId)
        {
            var messages = await _supportService.GetNewMessagesAsync(conversationId, lastMessageId);

            if (messages.Count > 0)
                await _supportService.MarkConversationAsReadByAdminAsync(conversationId);

            return Json(new { messages });
        }

        // ?? Yard\u0131mc\u0131lar ??????????????????????????????????????

        private int GetCurrentTenantId()
        {
            string? claim = User.FindFirst(ClaimConstants.TenantId)?.Value;
            return int.TryParse(claim, out int id) ? id : 0;
        }

        private int GetCurrentUserId()
        {
            string? claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(claim, out int id) ? id : 0;
        }
    }
}
