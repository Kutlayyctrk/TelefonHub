using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.Waste;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Teknisyen, TenantRole.Kasiyer)]
    public class WasteController : Controller
    {
        private readonly IWasteService _wasteService;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IPartManager _partManager;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<WasteController> _logger;

        public WasteController(
            IWasteService wasteService,
            IAccessoryManager accessoryManager,
            IPartManager partManager,
            ITenantResolver tenantResolver,
            ILogger<WasteController> logger)
        {
            _wasteService = wasteService;
            _accessoryManager = accessoryManager;
            _partManager = partManager;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            WasteStatus? status = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? itemType = null)
        {
            ViewData["Title"] = "Zayiler";
            ViewData["Breadcrumb"] = "Stok & Par\u00e7alar / Zayiler";

            IEnumerable<WasteRecordReadDto> records =
                await _wasteService.GetFilteredAsync(status, startDate, endDate, itemType);

            ViewBag.StatusFilter = status;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.ItemTypeFilter = itemType;
            ViewBag.IsYonetici = IsYonetici();

            return View(records);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Zayi Kayd\u0131";
            ViewData["Breadcrumb"] = "Stok & Par\u00e7alar / Zayiler / Yeni";
            await PopulateDropdownsAsync();
            return View(new WasteRecordCreateDto());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WasteRecordCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync();
                return View(dto);
            }

            try
            {
                int userId = GetCurrentUserId();
                WasteRecordReadDto record = await _wasteService.CreateAsync(dto, userId);

                if (IsYonetici())
                {
                    await _wasteService.ApproveAsync(record.Id, userId);
                    TempData["Success"] = "Zayi kayd\u0131 olu\u015fturuldu ve otomatik olarak onayand\u0131. Stok g\u00fcncellendi, gider kaydedildi.";
                }
                else
                {
                    TempData["Success"] = "Zayi talebi olu\u015fturuldu. Y\u00f6netici onay\u0131 bekleniyor.";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Zayi kayd\u0131 olu\u015fturulurken hata olu\u015ftu.");
                ModelState.AddModelError(string.Empty, "Bir hata olu\u015ftu. L\u00fctfen tekrar deneyin.");
            }

            await PopulateDropdownsAsync();
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Approve(WasteApproveDto dto)
        {
            try
            {
                int userId = GetCurrentUserId();
                await _wasteService.ApproveAsync(dto.Id, userId);
                TempData["Success"] = "Zayi kayd\u0131 onayand\u0131. Stok g\u00fcncellendi ve gider kaydedildi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Zayi onaylan\u0131rken hata olu\u015ftu. Id: {Id}", dto.Id);
                TempData["Error"] = "Bir hata olu\u015ftu. L\u00fctfen tekrar deneyin.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Reject(WasteRejectDto dto)
        {
            try
            {
                int userId = GetCurrentUserId();
                await _wasteService.RejectAsync(dto.Id, userId, dto.RejectionNote);
                TempData["Success"] = "Zayi talebi reddedildi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Zayi reddedilirken hata olu\u015ftu. Id: {Id}", dto.Id);
                TempData["Error"] = "Bir hata olu\u015ftu. L\u00fctfen tekrar deneyin.";
            }

            return RedirectToAction(nameof(Index));
        }

        // Yardimcilar

        private bool IsYonetici()
        {
            var tenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (User.IsInRole(RoleConstants.SuperAdmin)) return true;
            if (tenantRoleClaim != null && int.TryParse(tenantRoleClaim, out int roleValue))
                return ((TenantRole)roleValue).HasFlag(TenantRole.Yonetici);
            return false;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim != null && int.TryParse(userIdClaim, out int userId))
                return userId;
            throw new InvalidOperationException("Kullan\u0131c\u0131 kimli\u011fi bulunamad\u0131.");
        }

        private async Task PopulateDropdownsAsync()
        {
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync();
            IEnumerable<PartReadDto> parts = await _partManager.GetAllAsync();
            ViewBag.Accessories = accessories.OrderBy(a => a.Name).ToList();
            ViewBag.Parts = parts.OrderBy(p => p.Name).ToList();
        }
    }
}
