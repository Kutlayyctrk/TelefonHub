using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Entities;
using TT.Domain.Utilities;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    public class OwnerDashboardController : Controller
    {
        private readonly IOwnerDashboardService _ownerDashboardService;
        private readonly ITenantOwnerService _tenantOwnerService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<OwnerDashboardController> _logger;

        public OwnerDashboardController(
            IOwnerDashboardService ownerDashboardService,
            ITenantOwnerService tenantOwnerService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<OwnerDashboardController> logger)
        {
            _ownerDashboardService = ownerDashboardService;
            _tenantOwnerService = tenantOwnerService;
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            var data = await _ownerDashboardService.GetOwnerDashboardAsync(tenantOwnerId);
            if (data == null)
                return RedirectToAction("Index", "Home");

            var branchColors = new[] { "#6366f1", "#10b981", "#f59e0b", "#ef4444", "#8b5cf6", "#06b6d4", "#ec4899", "#84cc16" };

            var model = new OwnerDashboardViewModel
            {
                TotalActiveRepairs = data.TotalActiveRepairs,
                TotalLowStock = data.TotalLowStock,
                TotalDailyRevenue = data.TotalDailyRevenue,
                TotalUpcomingPayments = data.TotalUpcomingPayments,
                ChartLabels = data.ChartLabels
            };

            for (int i = 0; i < data.Branches.Count; i++)
            {
                var b = data.Branches[i];
                string color = branchColors[i % branchColors.Length];
                model.Branches.Add(new OwnerBranchViewModel
                {
                    TenantId = b.TenantId,
                    CompanyName = b.CompanyName,
                    BranchColor = color,
                    ActiveRepairsCount = b.ActiveRepairsCount,
                    LowStockCount = b.LowStockCount,
                    DailyRevenue = b.DailyRevenue,
                    UpcomingPaymentsTotal = b.UpcomingPaymentsTotal,
                    ManagerCanViewProfit = b.ManagerCanViewProfit
                });
            }

            for (int i = 0; i < data.BranchChartData.Count; i++)
            {
                var c = data.BranchChartData[i];
                string color = branchColors[i % branchColors.Length];
                model.BranchChartData.Add(new OwnerBranchChartData
                {
                    CompanyName = c.CompanyName,
                    Color = color,
                    DailyRevenues = c.DailyRevenues
                });
            }

            ViewData["Title"] = "Patron Paneli";
            ViewData["Breadcrumb"] = "Patron Paneli";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SwitchTenant(int tenantId)
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return Forbid();

            bool isValid = await _ownerDashboardService.ValidateOwnerTenantAsync(tenantOwnerId, tenantId);
            if (!isValid)
                return Forbid();

            // Get the current user
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Forbid();

            // Update the user's TenantId to the selected branch (bypasses query filter)
            await _tenantOwnerService.SetOwnerBranchAsync(user.Id, tenantId);
            user.TenantId = tenantId;

            // Re-sign in to refresh claims with the new TenantId
            await _signInManager.RefreshSignInAsync(user);

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnToOwnerPanel()
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Index", "Home");

            // Reset TenantId so claims reflect owner-level (no active branch)
            await _tenantOwnerService.ClearOwnerTenantAsync(user.Id);
            user.TenantId = null;

            // Refresh claims with cleared TenantId
            await _signInManager.RefreshSignInAsync(user);

            return RedirectToAction("Index", "OwnerDashboard");
        }

        public async Task<IActionResult> RevenueExpenseReport(DateTime? startDate, DateTime? endDate)
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            // Default to current month
            DateTime now = DateTime.UtcNow;
            DateTime start = (startDate ?? new DateTime(now.Year, now.Month, 1)).Date;
            DateTime end = (endDate ?? start.AddMonths(1).AddDays(-1)).Date;

            // Use exclusive end date for querying (matches /Report/Sales logic)
            DateTime endExclusive = end.AddDays(1);

            var data = await _ownerDashboardService.GetRevenueExpenseReportAsync(tenantOwnerId, start, endExclusive);
            if (data == null)
                return RedirectToAction("Index", "OwnerDashboard");

            // Restore the user-selected end date for display
            data.EndDate = end;

            ViewData["Title"] = "Genel Gelir Gider Raporu";
            ViewData["Breadcrumb"] = "Genel Gelir Gider Raporu";
            ViewData["ActiveMenu"] = "RevenueExpenseReport";
            return View(data);
        }

        public async Task<IActionResult> BranchComparisonReport(int? year, int? month, [FromQuery] List<int>? tenantIds = null)
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            DateTime now = DateTime.UtcNow;
            int y = year ?? now.Year;
            int m = month ?? now.Month;

            var data = await _ownerDashboardService.GetBranchComparisonReportAsync(tenantOwnerId, y, m, tenantIds);
            if (data == null)
                return RedirectToAction("Index", "OwnerDashboard");

            ViewData["Title"] = "\u015eube Kar\u015f\u0131la\u015ft\u0131rma Raporu";
            ViewData["Breadcrumb"] = "\u015eube Kar\u015f\u0131la\u015ft\u0131rma Raporu";
            ViewData["ActiveMenu"] = "BranchComparisonReport";
            return View(data);
        }

        public async Task<IActionResult> TargetDistribution(int? year, int? month)
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            var now = TTDateTime.Now;
            int y = year ?? now.Year;
            int m = month ?? now.Month;

            var data = await _ownerDashboardService.GetTargetDistributionAsync(tenantOwnerId, y, m);
            if (data == null)
                return RedirectToAction("Index", "OwnerDashboard");

            ViewData["Title"] = "Hedef Da\u011f\u0131t\u0131m\u0131";
            ViewData["Breadcrumb"] = "Hedef Da\u011f\u0131t\u0131m\u0131";
            ViewData["ActiveMenu"] = "TargetDistribution";
            return View(data);
        }

        public async Task<IActionResult> BranchSettings()
        {
            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return RedirectToAction("Index", "Home");

            var branches = await _ownerDashboardService.GetBranchSettingsAsync(tenantOwnerId);

            ViewData["Title"] = "\u015eube Ayarlar\u0131";
            ViewData["Breadcrumb"] = "\u015eube Ayarlar\u0131";
            ViewData["ActiveMenu"] = "BranchSettings";
            return View(branches);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBranchTarget([FromBody] OwnerSaveBranchTargetRequest request)
        {
            if (request == null)
                return Json(new { success = false, message = "Ge\u00e7ersiz istek." });

            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return Json(new { success = false, message = "Yetki hatas\u0131." });

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { success = false, message = "Kullan\u0131c\u0131 bulunamad\u0131." });

            bool result = await _ownerDashboardService.SaveBranchTargetAsync(tenantOwnerId, user.Id, request);
            if (!result)
                return Json(new { success = false, message = "Hedef kaydedilemedi. Tarih penceresi (1-5) d\u0131\u015f\u0131nda olabilirsiniz veya \u015fube size ait de\u011fil." });

            return Json(new { success = true, message = "Hedef ba\u015far\u0131yla kaydedildi." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleManagerCanViewProfit([FromBody] ToggleManagerCanViewProfitRequest request)
        {
            if (request == null)
                return Json(new { success = false, message = "Ge\u00e7ersiz istek." });

            string? ownerIdClaim = User.FindFirst(ClaimConstants.TenantOwnerId)?.Value;
            if (!int.TryParse(ownerIdClaim, out int tenantOwnerId) || tenantOwnerId <= 0)
                return Json(new { success = false, message = "Yetki hatas\u0131." });

            bool result = await _ownerDashboardService.ToggleManagerCanViewProfitAsync(
                tenantOwnerId, request.TenantId, request.CanViewProfit);

            if (!result)
                return Json(new { success = false, message = "\u015eube bulunamad\u0131 veya size ait de\u011fil." });

            return Json(new { success = true, message = "Yetki ba\u015far\u0131yla g\u00fcncellendi." });
        }
    }

    public class ToggleManagerCanViewProfitRequest
    {
        public int TenantId { get; set; }
        public bool CanViewProfit { get; set; }
    }
}
