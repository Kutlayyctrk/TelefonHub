using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Services;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [AllowAnonymous]
    public class LegalController : Controller
    {
        private readonly ISubscriptionService _subscriptionService;

        public LegalController(ISubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        [HttpGet]
        public IActionResult TermsOfService()
        {
            ViewData["Title"] = "Kullaným Koþullarý";
            return View();
        }

        [HttpGet]
        public IActionResult PrivacyPolicy()
        {
            ViewData["Title"] = "Gizlilik Politikasý";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SalesAgreement(string? type, string? plan)
        {
            ViewData["Title"] = "Mesafeli Satýþ Sözleþmesi";

            ViewBag.ProductType = type ?? "subscription";
            ViewBag.PlanName = plan;

            var soloDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Solo);
            var ekipDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Ekip);
            var zincirDef = await _subscriptionService.GetPlanDefinitionAsync(SubscriptionPlan.Zincir);

            ViewBag.SoloMonthlyPrice = soloDef?.MonthlyPrice ?? 750m;
            ViewBag.EkipMonthlyPrice = ekipDef?.MonthlyPrice ?? 900m;
            ViewBag.ZincirMonthlyPrice = zincirDef?.MonthlyPrice ?? 2000m;

            ViewBag.SmsPackagePrice = 500m;

            return View();
        }

        [HttpGet]
        public IActionResult CancellationPolicy()
        {
            ViewData["Title"] = "Tüketici Haklarý – Cayma – Ýptal Ýade Koþullarý";
            return View();
        }
    }
}
