using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.UI.Controllers
{
    [Authorize(Policy = RoleConstants.SuperAdminPolicy)]
    public class IyzicoSetupController : Controller
    {
        private readonly IIyzicoSubscriptionService _iyzicoService;
        private readonly AppDbContext _context;
        private readonly ILogger<IyzicoSetupController> _logger;

        public IyzicoSetupController(
            IIyzicoSubscriptionService iyzicoService,
            AppDbContext context,
            ILogger<IyzicoSetupController> logger)
        {
            _iyzicoService = iyzicoService;
            _context = context;
            _logger = logger;
        }

        [HttpGet("Admin/IyzicoSetup")]
        public async Task<IActionResult> Index()
        {
            var plans = await _context.SubscriptionPlanDefinitions
                .AsNoTracking()
                .Where(p => p.PlanType != SubscriptionPlan.Trial)
                .OrderBy(p => (int)p.PlanType)
                .ToListAsync();

            ViewData["Title"] = "Iyzico Abonelik Kurulumu";
            ViewData["ActiveMenu"] = "IyzicoSetup";
            return View(plans);
        }

        [HttpPost("Admin/IyzicoSetup/SetupPlans")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetupPlans()
        {
            try
            {
                // Step 1: Create the product on Iyzico
                var productRef = await _iyzicoService.CreateProductAsync(
                    "TelefonHub Abonelik",
                    "TelefonHub SaaS aylik abonelik planlari");

                if (string.IsNullOrEmpty(productRef))
                {
                    TempData["Error"] = "Iyzico'da ürün oluþturulamadý. API anahtarlarýný ve BaseUrl'i kontrol edin. Canlý ortam için BaseUrl: https://api.iyzipay.com olmalýdýr. Detay için sunucu loglarýný inceleyin.";
                    return Redirect("/Admin/IyzicoSetup");
                }

                _logger.LogInformation("Iyzico product created with reference: {Ref}", productRef);

                // Step 2: Create pricing plans for each subscription tier (Trial hariç, Passive hariç)
                var planDefs = await _context.SubscriptionPlanDefinitions
                    .Where(p => p.PlanType != SubscriptionPlan.Trial && p.Status != DataStatus.Passive)
                    .OrderBy(p => (int)p.PlanType)
                    .ToListAsync();

                if (planDefs.Count == 0)
                {
                    _logger.LogWarning("No active plan definitions found in database for Iyzico setup");
                    TempData["Error"] = "Veritabanýnda aktif plan tanýmý bulunamadý. SubscriptionPlanDefinitions tablosunu kontrol edin.";
                    return Redirect("/Admin/IyzicoSetup");
                }

                _logger.LogInformation("Found {Count} plan definitions to setup on Iyzico", planDefs.Count);

                int successCount = 0;
                var errors = new List<string>();

                foreach (var planDef in planDefs)
                {
                    if (!string.IsNullOrEmpty(planDef.IyzicoPricingPlanReferenceCode))
                    {
                        _logger.LogInformation("Plan {Name} already has Iyzico reference: {Ref}, skipping.",
                            planDef.Name, planDef.IyzicoPricingPlanReferenceCode);
                        successCount++;
                        continue;
                    }

                    // Monthly price + KDV (%20)
                    var priceWithKdv = Math.Round(planDef.MonthlyPrice * 1.20m, 2);

                    _logger.LogInformation("Creating Iyzico plan for {Name}: Price={Price}, PriceWithKDV={PriceKDV}, ProductRef={ProductRef}",
                        planDef.DisplayName, planDef.MonthlyPrice, priceWithKdv, productRef);

                    var planRef = await _iyzicoService.CreatePlanAsync(
                        productReferenceCode: productRef,
                        planName: $"{planDef.DisplayName} Aylik",
                        price: priceWithKdv,
                        currencyCode: "TRY",
                        paymentIntervalCount: 1,
                        paymentInterval: "MONTHLY");

                    if (!string.IsNullOrEmpty(planRef))
                    {
                        planDef.IyzicoPricingPlanReferenceCode = planRef;
                        successCount++;
                        _logger.LogInformation("Iyzico plan created for {Name}: {Ref}", planDef.Name, planRef);
                    }
                    else
                    {
                        errors.Add(planDef.DisplayName);
                        _logger.LogError("Failed to create Iyzico plan for {Name} (Price: {Price} TRY)", planDef.Name, priceWithKdv);
                    }
                }

                await _context.SaveChangesAsync();

                if (errors.Count > 0)
                {
                    TempData["Error"] = $"Bazý planlar oluþturulamadý: {string.Join(", ", errors)}. Loglarý kontrol edin.";
                }

                TempData["Success"] = $"Iyzico kurulumu tamamlandý. {successCount}/{planDefs.Count} plan baþarýyla oluþturuldu.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Iyzico setup failed");
                TempData["Error"] = $"Iyzico kurulumu sýrasýnda hata oluþtu: {ex.Message}";
            }

            return Redirect("/Admin/IyzicoSetup");
        }
    }
}
