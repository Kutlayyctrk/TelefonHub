using Microsoft.AspNetCore.Authorization;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Globalization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.Feedback;
using TT.Application.DTOs.Sale;
using TT.Application.Managers;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.Application.Services;
using TT.Domain.Utilities;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IDashboardService _dashboardService;
        private readonly IFeedbackService _feedbackService;
        private readonly ITenantResolver _tenantResolver;
        private readonly ITargetService _targetService;
        private readonly IFeatureAccessService _featureAccess;
        private readonly ITodoItemManager _todoItemManager;
        private readonly IMapper _mapper;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            IDashboardService dashboardService,
            IFeedbackService feedbackService,
            ITenantResolver tenantResolver,
            ITargetService targetService,
            IFeatureAccessService featureAccess,
            ITodoItemManager todoItemManager,
            IMapper mapper,
            ILogger<HomeController> logger)
        {
            _dashboardService = dashboardService;
            _feedbackService = feedbackService;
            _tenantResolver = tenantResolver;
            _targetService = targetService;
            _featureAccess = featureAccess;
            _todoItemManager = todoItemManager;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            // SuperAdmin not impersonating → go to admin panel
            if (User.IsInRole(RoleConstants.SuperAdmin) && User.FindFirst(ClaimConstants.IsImpersonating)?.Value != "true")
                return Redirect("/Admin/Dashboard");

            // TenantOwner (patron) → OwnerDashboard (şubeye geçiş yapmadıysa)
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (int.TryParse(ownerIdClaim, out int ownerId) && ownerId > 0)
            {
                string? tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value;
                bool hasActiveTenant = int.TryParse(tenantIdClaim, out int tid) && tid > 0;
                if (!hasActiveTenant)
                    return RedirectToAction("Index", "OwnerDashboard");
            }

            // Teknisyen-only users should not see the Dashboard
            string? roleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            if (int.TryParse(roleClaim, out int roleInt))
            {
                TenantRole roles = (TenantRole)roleInt;
                if (roles.HasFlag(TenantRole.Teknisyen) && !roles.HasFlag(TenantRole.Yonetici) && !roles.HasFlag(TenantRole.Kasiyer))
                    return RedirectToAction("Index", "Repair");

                // Satış Personeli-only → mobile barcode flow
                if (roles.HasFlag(TenantRole.SatisPersoneli)
                    && !roles.HasFlag(TenantRole.Yonetici)
                    && !roles.HasFlag(TenantRole.Kasiyer)
                    && !roles.HasFlag(TenantRole.Teknisyen))
                    return RedirectToAction("Mobile", "SaleDraft");
            }

            ViewData["Title"] = "Dashboard";
            ViewData["Breadcrumb"] = "Dashboard";

            int tenantId = _tenantResolver.GetCurrentTenantId();
            var summary = await _dashboardService.GetSummaryAsync(tenantId);

            // AutoMapper: DashboardSummaryDto → DashboardViewModel
            var model = _mapper.Map<DashboardViewModel>(summary);

            ViewBag.PlayAlert = summary.UpcomingDeliveriesCount > 0;

            // Daily target data
            try
            {
                var dailyTargetData = await _targetService.GetDailyTargetDataAsync(tenantId, TTDateTime.Today);
                model.DailyTarget = dailyTargetData;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Günlük hedef verileri yüklenirken hata oluştu.");
                model.DailyTarget = null;
            }

            // Current user ID for staff filtering
            string? userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            model.CurrentUserId = int.TryParse(userIdClaim, out int uid) ? uid : 0;

            // Pending todo items
            try
            {
                model.PendingTodoCount = await _todoItemManager.GetPendingCountAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Bekleyen görev sayısı yüklenirken hata oluştu.");
                model.PendingTodoCount = 0;
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitFeedback(FeedbackCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Message))
            {
                TempData["Error"] = "Mesaj alanı zorunludur.";
                return RedirectToAction(nameof(Index));
            }

            int tenantId = _tenantResolver.GetCurrentTenantId();
            string? userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (tenantId <= 0 || string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                TempData["Error"] = "Geri bildirim gönderilemedi.";
                return RedirectToAction(nameof(Index));
            }

            await _feedbackService.CreateFeedbackAsync(tenantId, userId, dto);
            TempData["Success"] = "Geri bildiriminiz başarıyla gönderildi. Teşekkür ederiz!";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> LowStock(
            [FromServices] IPartManager partManager,
            [FromServices] IAccessoryManager accessoryManager)
        {
            ViewData["Title"] = "Düşük Stok";
            ViewData["Breadcrumb"] = "Dashboard / Düşük Stok";

            var lowStockParts = await partManager.GetLowStockAsync();
            var lowStockAccessories = await accessoryManager.GetLowStockAsync();

            ViewBag.LowStockParts = lowStockParts;
            ViewBag.LowStockAccessories = lowStockAccessories;

            return View();
        }

        public async Task<IActionResult> DailyRevenue(
            [FromServices] ISaleService salesService,
            [FromServices] IRepairService repairService,
            [FromQuery] string? date)
        {
            ViewData["Title"] = "Günlük Gelir";
            ViewData["Breadcrumb"] = "Dashboard / Günlük Gelir";

            DateTime selectedDate;
            if (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out DateTime parsedDate))
                selectedDate = parsedDate.Date;
            else
                selectedDate = TTDateTime.Today;

            DateTime dayStart = selectedDate;
            DateTime dayEnd = selectedDate.AddDays(1);

            List<Application.DTOs.Sale.SalesHistoryItemDto> sales = await salesService.GetSalesHistoryAsync(dayStart, dayEnd) ?? [];
            List<Application.DTOs.Repair.RepairHistoryItemDto> repairs = await repairService.GetCompletedRepairsAsync(dayStart, dayEnd) ?? [];

            decimal totalRevenue = sales.Sum(s => s.SalePrice) + repairs.Sum(r => r.TotalRevenue);

            string? dashTenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            bool dashIsYonetici = false;
            if (int.TryParse(dashTenantRoleClaim, out int dashRoleInt))
            {
                var dashUserRoles = (TenantRole)dashRoleInt;
                dashIsYonetici = User.IsInRole(RoleConstants.SuperAdmin) || dashUserRoles.HasFlag(TenantRole.Yonetici);
            }

            ViewBag.Sales = sales;
            ViewBag.Repairs = repairs;
            ViewBag.TotalRevenue = totalRevenue;
            // Yeni ayrıştırılmış toplamlar
            ViewBag.TotalSalesRevenue = sales.Sum(s => s.SalePrice);
            ViewBag.TotalRepairRevenue = repairs.Sum(r => r.TotalRevenue);
            // Kar hesabı (yalnızca yöneticiler görecek, view içerisinde gizleniyor ama serviste de hesaplanıyor)
            ViewBag.TotalProfit = sales.Sum(s => s.TotalProfit) + repairs.Sum(r => r.TotalProfit);

            // Ödeme tipi dağılımı hesaplama (satışlar + tamirler)
            decimal paymentCash = 0m;
            decimal paymentCard = 0m;
            decimal paymentTransfer = 0m;

            foreach (var s in sales)
            {
                switch (s.PaymentType)
                {
                    case "Nakit":
                        paymentCash += s.SalePrice;
                        break;
                    case "KrediKarti":
                        paymentCard += s.SalePrice;
                        break;
                    case "Havale":
                        paymentTransfer += s.SalePrice;
                        break;
                    default:
                        paymentCash += s.SalePrice; // Varsayılan olarak nakit kabul et
                        break;
                }
            }

            foreach (var r in repairs)
            {
                switch (r.PaymentStatus)
                {
                    case PaymentStatus.PaidCash:
                        paymentCash += r.TotalRevenue;
                        break;
                    case PaymentStatus.PaidCard:
                        paymentCard += r.TotalRevenue;
                        break;
                    case PaymentStatus.PaidTransfer:
                        paymentTransfer += r.TotalRevenue;
                        break;
                    // Unpaid repairs are not included in payment breakdown
                }
            }

            ViewBag.PaymentCash = paymentCash;
            ViewBag.PaymentCard = paymentCard;
            ViewBag.PaymentTransfer = paymentTransfer;

            ViewBag.IsYonetici = dashIsYonetici;
            ViewBag.Date = selectedDate;

            // Daily target data for Günlük Hedef card
            int tenantIdForTarget = _tenantResolver.GetCurrentTenantId();
            try
            {
                var dailyTargetData = await _targetService.GetDailyTargetDataAsync(tenantIdForTarget, selectedDate);
                ViewBag.DailyTarget = dailyTargetData;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "DailyRevenue: Günlük hedef verileri yüklenirken hata oluştu.");
                ViewBag.DailyTarget = null;
            }

            // Current user ID for staff filtering
            string? drUserIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            ViewBag.CurrentUserId = int.TryParse(drUserIdClaim, out int drUid) ? drUid : 0;

            return View();
        }

        public async Task<IActionResult> DailyTarget()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();

            if (!await _featureAccess.HasStaffGoalsAccessAsync(tenantId))
            {
                ViewData["Title"] = "G\u00fcnl\u00fck Hedef Takibi";
                ViewData["Breadcrumb"] = "Dashboard / G\u00fcnl\u00fck Hedef Takibi";
                return View("_PlanUpgradeMessage", new PlanUpgradeMessageViewModel
                {
                    FeatureName = "Hedef Takip",
                    RequiredPlan = "Ekip"
                });
            }

            ViewData["Title"] = "G\u00fcnl\u00fck Hedef Takibi";
            ViewData["Breadcrumb"] = "Dashboard / G\u00fcnl\u00fck Hedef Takibi";

            DailyTargetDto? dailyTargetData = null;
            try
            {
                dailyTargetData = await _targetService.GetDailyTargetDataAsync(tenantId, TTDateTime.Today);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Günlük hedef verileri yüklenirken hata oluştu.");
            }

            string? dashTenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value;
            bool isYonetici = false;
            if (int.TryParse(dashTenantRoleClaim, out int dashRoleInt))
            {
                var dashUserRoles = (TenantRole)dashRoleInt;
                isYonetici = User.IsInRole(RoleConstants.SuperAdmin) || dashUserRoles.HasFlag(TenantRole.Yonetici);
            }

            string? userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int currentUserId = int.TryParse(userIdClaim, out int uid) ? uid : 0;

            bool isKasiyer = false;
            if (int.TryParse(User.FindFirst(ClaimConstants.TenantRole)?.Value, out int kasRoleInt))
            {
                var kasRoles = (TenantRole)kasRoleInt;
                isKasiyer = kasRoles.HasFlag(TenantRole.Kasiyer) && !isYonetici;
            }

            ViewBag.DailyTarget = dailyTargetData;
            ViewBag.IsYonetici = isYonetici;
            ViewBag.IsKasiyer = isKasiyer;
            ViewBag.CurrentUserId = currentUserId;
            ViewBag.Today = TTDateTime.Today;

            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(
            [FromServices] IWebHostEnvironment env)
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                IsDevelopment = env.IsDevelopment()
            });
        }
    }
}
