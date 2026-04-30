using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TT.Application.Authorization;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.Domain.Utilities;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici)]
    public class TargetController : Controller
    {
        private readonly ITargetService _targetService;
        private readonly IFeatureAccessService _featureAccessService;

        public TargetController(ITargetService targetService, IFeatureAccessService featureAccessService)
        {
            _targetService = targetService;
            _featureAccessService = featureAccessService;
        }

        private int GetCurrentTenantId() =>
            int.Parse(User.FindFirstValue(ClaimConstants.TenantId)!);

        [HttpGet]
        public async Task<IActionResult> Index(int? month, int? year)
        {
            ViewData["Title"] = "Hedefler";
            ViewData["Breadcrumb"] = "Hedefler";

            int tenantId = GetCurrentTenantId();

            bool hasAccess = await _featureAccessService.HasStaffGoalsAccessAsync(tenantId);
            if (!hasAccess)
                return RedirectToAction("Renew", "Subscription");

            DateTime now = TTDateTime.Now;
            int m = month ?? now.Month;
            int y = year ?? now.Year;

            TargetPageDto data;
            try
            {
                data = await _targetService.GetTargetPageDataAsync(tenantId, m, y);
            }
            catch (Exception)
            {
                data = new TargetPageDto { Month = m, Year = y };
                TempData["Error"] = "Hedef verileri yüklenirken bir hata oluþtu. Lütfen veritabaný migration'larýnýn güncel olduðundan emin olun.";
            }

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveTarget([FromBody] SaveTargetRequestDto request)
        {
            if (request == null)
                return Json(new { success = false, message = "Geçersiz istek." });

            int todayDay = TTDateTime.Now.Day;
            if (todayDay < 1 || todayDay > 5)
                return Json(new { success = false, message = "Hedef deðiþikliði her ayýn 1-5. günleri arasýnda yapýlabilir." });

            int tenantId = GetCurrentTenantId();

            bool hasAccess = await _featureAccessService.HasStaffGoalsAccessAsync(tenantId);
            if (!hasAccess)
                return Json(new { success = false, message = "Bu özelliðe eriþiminiz yok." });

            try
            {
                await _targetService.SaveTargetAsync(tenantId, request);
                return Json(new { success = true, message = "Hedef kaydedildi." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Hedef kaydedilirken bir hata oluþtu." });
            }
        }
    }
}
