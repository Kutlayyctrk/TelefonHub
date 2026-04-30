using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using TT.Application.DTOs.Sale;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.UI.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TT.Domain.Entities;

namespace TT.UI.Controllers
{
    [Authorize]
    public class SaleDraftController : Controller
    {
        private readonly ISaleDraftService _saleDraftService;
        private readonly ITenantResolver _tenantResolver;
        private readonly ITargetService _targetService;
        private readonly IFeatureAccessService _featureAccess;
        private readonly ILogger<SaleDraftController> _logger;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ISaleService _saleService;

        public SaleDraftController(
            ISaleDraftService saleDraftService,
            ITenantResolver tenantResolver,
            ITargetService targetService,
            IFeatureAccessService featureAccess,
            ILogger<SaleDraftController> logger,
            UserManager<ApplicationUser> userManager,
            ISaleService saleService)
        {
            _saleDraftService = saleDraftService;
            _tenantResolver = tenantResolver;
            _targetService = targetService;
            _featureAccess = featureAccess;
            _logger = logger;
            _userManager = userManager;
            _saleService = saleService;
        }

        // Satış Personeli – Mobil Dashboard
        [HttpGet]
        public async Task<IActionResult> Mobile()
        {
            if (!IsSatisPersoneliOnly())
                return Forbid();

            string? userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            ApplicationUser? user = null;
            if (int.TryParse(userIdStr, out int userId))
            {
                user = await _userManager.FindByIdAsync(userId.ToString());
            }

            int tenantId = _tenantResolver.GetCurrentTenantId();

            if (!await _featureAccess.HasMobileBarcodeSalesAccessAsync(tenantId))
            {
                ViewData["Title"] = "Mobil Barkodlu Satış";
                return View("_PlanUpgradeMessage", new PlanUpgradeMessageViewModel
                {
                    FeatureName = "Mobil Barkodlu Satış",
                    RequiredPlan = "Ekip"
                });
            }

            ViewBag.HasStaffGoals = await _featureAccess.HasStaffGoalsAccessAsync(tenantId);
            ViewBag.CanDirectSale = user?.CanMakeDirectSale ?? false;
            ViewData["Title"] = "Satış";
            ViewData["HideFooter"] = true;
            return View();
        }

        // ?? Barkod ile ürün arama (authenticated, tenant-scoped) ???????????
        [HttpGet]
        public async Task<IActionResult> LookupBarcode(string barcode)
        {
            if (!CanUseDraftFeature())
                return Forbid();

            if (string.IsNullOrWhiteSpace(barcode))
                return Json(new { found = false });

            int tenantId = _tenantResolver.GetCurrentTenantId();
            BarcodeProductDto result = await _saleDraftService.LookupBarcodeAsync(barcode.Trim(), tenantId);
            return Json(result);
        }

        // ?? Satış Personeli – Taslak oluştur ??????????????????????????????
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] SaleDraftCreateDto dto)
        {
            if (!IsSatisPersoneliOnly())
                return Json(new { success = false, message = "Yetkiniz yok." });

            if (string.IsNullOrWhiteSpace(dto?.CustomerName))
                return Json(new { success = false, message = "Müşteri adı zorunludur." });

            if (dto.Items == null || dto.Items.Count == 0)
                return Json(new { success = false, message = "Sepette en az bir ürün olmalıdır." });

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                string? userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int userId = int.TryParse(userIdStr, out int uid) ? uid : 0;

                SaleDraftReadDto draft = await _saleDraftService.CreateAsync(dto, userId, tenantId);
                return Json(new { success = true, message = "Sepet kasaya gönderildi.", draftId = draft.Id });
            }
            catch (ArgumentException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Taslak oluşturma hatası.");
                return Json(new { success = false, message = "Bir hata oluştu, lütfen tekrar deneyin." });
            }
        }

        // ?? Kasiyer – Bekleyen taslak listesi (AJAX) ?????????????????????
        [HttpGet]
        public async Task<IActionResult> Pending()
        {
            if (!CanSeePendingDrafts())
                return Json(new List<object>());

            int tenantId = _tenantResolver.GetCurrentTenantId();
            List<SaleDraftReadDto> drafts = await _saleDraftService.GetPendingAsync(tenantId);

            return Json(drafts.Select(d => new
            {
                d.Id,
                d.CustomerName,
                d.ItemCount,
                estimatedTotal = d.EstimatedTotal,
                createdByUserName = d.CreatedByUserName,
                createdDate = d.CreatedDate.ToString("dd.MM.yyyy HH:mm")
            }));
        }

        // ?? Kasiyer – Taslak öğelerini sepete yükle (AJAX) ???????????????
        [HttpGet]
        public async Task<IActionResult> LoadDraft(int id)
        {
            if (!CanSeePendingDrafts())
                return Json(new { success = false, message = "Yetkiniz yok." });

            int tenantId = _tenantResolver.GetCurrentTenantId();
            SaleDraftReadDto? draft = await _saleDraftService.GetByIdAsync(id, tenantId);

            if (draft == null)
                return Json(new { success = false, message = "Taslak bulunamadı." });

            if (draft.DraftStatus != SaleDraftStatus.Bekliyor)
                return Json(new { success = false, message = "Bu taslak artık beklemede değil." });

            return Json(new
            {
                success = true,
                draft.Id,
                draft.CustomerName,
                items = draft.Items
            });
        }

        // ?? Kasiyer – Taslağı tamamlandı olarak işaretle ?????????????????
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            if (!CanSeePendingDrafts())
                return Json(new { success = false, message = "Yetkiniz yok." });

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                string? userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int userId = int.TryParse(userIdStr, out int uid) ? uid : 0;

                await _saleDraftService.CompleteDraftAsync(id, userId, tenantId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Taslak tamamlama hatası. DraftId={Id}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ?? Kasiyer – Taslağı iptal et ????????????????????????????????????
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (!CanSeePendingDrafts())
                return Json(new { success = false, message = "Yetkiniz yok." });

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                await _saleDraftService.CancelDraftAsync(id, tenantId);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Taslak iptal hatası. DraftId={Id}", id);
                return Json(new { success = false, message = ex.Message });
            }
        }

        // Doğrudan Satış
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DirectSale([FromBody] CartSaleRequest? request)
        {
            if (!IsSatisPersoneliOnly())
                return Json(new { success = false, message = "Yetkiniz yok." });

            if (request == null)
                return Json(new { success = false, message = "Geçersiz istek verisi." });

            if ((request.Devices == null || request.Devices.Count == 0) && (request.Accessories == null || request.Accessories.Count == 0))
                return Json(new { success = false, message = "Sepet boş." });

            string? userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out int userId))
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null || !user.CanMakeDirectSale)
                return Json(new { success = false, message = "Doğrudan satış yetkiniz yok." });

            try
            {
                var dto = new CartSaleRequestDto
                {
                    CustomerId = request.CustomerId,
                    CustomerName = string.IsNullOrWhiteSpace(request.CustomerName) ? null : request.CustomerName,
                    CustomerPhone = request.CustomerPhone,
                    IsYonetici = false,
                    PaymentType = request.PaymentType ?? "Nakit",
                    VatPercent = request.VatPercent,
                    CommissionPercent = request.CommissionPercent,
                    StaffId = userId,
                    Devices = request.Devices?.Select(d => new CartDeviceItemDto
                    {
                        DeviceId = d.DeviceId,
                        SalePrice = d.SalePrice
                    }).ToList() ?? new List<CartDeviceItemDto>(),
                    Accessories = request.Accessories?.Select(a => new CartAccessoryItemDto
                    {
                        AccessoryId = a.AccessoryId,
                        Quantity = a.Quantity,
                        SalePrice = a.SalePrice,
                        IsGift = a.IsGift
                    }).ToList() ?? new List<CartAccessoryItemDto>()
                };

                SaleCartResult result = await _saleService.ProcessCartSaleAsync(dto);
                if (result.Success)
                    return Json(new { success = true, message = "Satış başarıyla gerçekleştirildi." });
                else
                    return Json(new { success = false, message = string.Join(" | ", result.Errors) });
            }
            catch (ArgumentException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrudan satış işlemi sırasında hata oluştu. UserId={UserId}", userId);
                return Json(new { success = false, message = $"İşlem sırasında bir hata oluştu: {ex.Message}" });
            }
        }

        // ?? Satış Personeli – Kendi günlük hedef ilerlemesi (AJAX) ??????????
        [HttpGet]
        public async Task<IActionResult> TargetProgress()
        {
            if (!IsSatisPersoneliOnly())
                return Json(new { success = false, message = "Yetkiniz yok." });

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                string? userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                int userId = int.TryParse(userIdStr, out int uid) ? uid : 0;

                DailyTargetDto data = await _targetService.GetDailyTargetDataAsync(tenantId, TTDateTime.Today);

                StaffDailyTargetRowDto? myRow = data.StaffRows.FirstOrDefault(r => r.StaffId == userId);

                if (myRow == null || !myRow.HasTarget)
                    return Json(new { success = true, hasTarget = false });

                DailyTargetMetricsDto m = myRow.Metrics;
                return Json(new
                {
                    success = true,
                    hasTarget = true,
                    revenue = new
                    {
                        target = m.RevenueTodayTarget,
                        actual = m.RevenueTodayActual,
                        diff   = m.RevenueDiff
                    },
                    device = new
                    {
                        target = m.DeviceTodayTarget,
                        actual = m.DeviceTodayActual,
                        diff   = m.DeviceDiff
                    },
                    accessory = new
                    {
                        target = m.AccessoryTodayTarget,
                        actual = m.AccessoryTodayActual,
                        diff   = m.AccessoryDiff
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TargetProgress hata.");
                return Json(new { success = false, message = "Hedef verisi y\u00fcklenemedi." });
            }
        }

        // ?? Role helpers ??????????????????????????????????????????????????

        private TenantRole GetUserRoles()
        {
            string? claim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            return int.TryParse(claim, out int r) ? (TenantRole)r : TenantRole.None;
        }

        /// <summary>Sadece Satış Personeli rolüne sahip (Yönetici/Kasiyer değil).</summary>
        private bool IsSatisPersoneliOnly()
        {
            if (User.IsInRole(RoleConstants.SuperAdmin)) return false;
            TenantRole roles = GetUserRoles();
            return roles.HasFlag(TenantRole.SatisPersoneli)
                   && !roles.HasFlag(TenantRole.Yonetici)
                   && !roles.HasFlag(TenantRole.Kasiyer);
        }

        /// <summary>Satış Personeli veya Yönetici/Kasiyer barkod araması yapabilir.</summary>
        private bool CanUseDraftFeature()
        {
            if (User.IsInRole(RoleConstants.SuperAdmin)) return true;
            TenantRole roles = GetUserRoles();
            return roles.HasFlag(TenantRole.SatisPersoneli)
                || roles.HasFlag(TenantRole.Yonetici)
                || roles.HasFlag(TenantRole.Kasiyer);
        }

        /// <summary>Yönetici ve Kasiyer bekleyen taslakları görebilir.</summary>
        private bool CanSeePendingDrafts()
        {
            if (User.IsInRole(RoleConstants.SuperAdmin)) return true;
            TenantRole roles = GetUserRoles();
            return roles.HasFlag(TenantRole.Yonetici) || roles.HasFlag(TenantRole.Kasiyer);
        }
    }
}
