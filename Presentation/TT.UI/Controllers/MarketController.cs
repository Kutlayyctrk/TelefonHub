using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Market;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    public class MarketController : Controller
    {
        private readonly IMarketService _marketService;
        private readonly ILogger<MarketController> _logger;

        // Market bakýmda flag'i — bakým bitince false yapýn
        private const bool IsMarketUnderMaintenance = false;

        public MarketController(
            IMarketService marketService,
            ILogger<MarketController> logger)
        {
            _marketService = marketService;
            _logger = logger;
        }

        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            if (IsMarketUnderMaintenance)
            {
                // AJAX isteklerinde JSON dön
                if (context.HttpContext.Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                    context.HttpContext.Request.ContentType?.Contains("application/json") == true)
                {
                    context.Result = Json(new { success = false, message = "Market özelliði þu anda bakýmdadýr." });
                    return;
                }

                TempData["Error"] = "Market özelliði þu anda bakýmdadýr. En kýsa sürede tekrar hizmete açýlacaktýr.";
                context.Result = RedirectToAction("Index", "Home");
                return;
            }
            base.OnActionExecuting(context);
        }

        // Market Ana Sayfa (Herkes görebilir)

        [HttpGet]
        public async Task<IActionResult> Index(MarketSearchFilterDto filter)
        {
            ViewData["Title"] = "Market";
            ViewData["Breadcrumb"] = "Market";

            MarketSearchResultDto result = await _marketService.SearchAsync(filter);
            List<string> cities = await _marketService.GetAvailableCitiesAsync();
            List<string> brands = await _marketService.GetAvailableBrandsAsync();
            List<string> storages = await _marketService.GetAvailableStoragesAsync();
            List<string> colors = await _marketService.GetAvailableColorsAsync();

            ViewBag.Cities = cities;
            ViewBag.Brands = brands;
            ViewBag.Storages = storages;
            ViewBag.Colors = colors;
            ViewBag.Filter = filter;

            return View(result);
        }

        // Ýlçe listesi (AJAX)

        [HttpGet]
        public async Task<IActionResult> GetDistricts(string city)
        {
            List<string> districts = await _marketService.GetDistrictsAsync(city);
            return Json(districts);
        }

        // Model listesi (AJAX)

        [HttpGet]
        public async Task<IActionResult> GetModels(string? brandName)
        {
            List<string> models = await _marketService.GetAvailableModelsAsync(brandName);
            return Json(models);
        }

        // Ýlan Detayý

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            MarketListingDetailDto? detail = await _marketService.GetListingDetailAsync(id);
            if (detail == null) return NotFound();

            // Görüntülenme sayacýný artýr (kendi ilanýný gören tenant hariç)
            string tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            int currentTenantId = int.TryParse(tenantIdClaim, out int tid) ? tid : 0;
            try { await _marketService.IncrementViewCountAsync(id, currentTenantId); }
            catch (Exception ex) { _logger.LogWarning(ex, "Görüntülenme sayacý artýrýlamadý: ListingId={ListingId}", id); }

            ViewData["Title"] = $"{detail.BrandName} {detail.ModelName} - Market";
            ViewData["Breadcrumb"] = "Ýlan Detayý";

            return View(detail);
        }

        // Ýlanlarým

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> MyListings()
        {
            ViewData["Title"] = "Ýlanlarým";
            ViewData["Breadcrumb"] = "Ýlanlarým";

            List<MyMarketListingDto> listings = await _marketService.GetMyListingsAsync();
            return View(listings);
        }

        // Markete Ekle

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Add(int deviceId)
        {
            ViewData["Title"] = "Markete Ekle";
            ViewData["Breadcrumb"] = "Markete Ekle";

            // Konum kontrolü
            bool hasLocation = await _marketService.HasTenantLocationAsync();
            ViewBag.HasLocation = hasLocation;
            ViewBag.DeviceId = deviceId;

            if (hasLocation)
            {
                TenantLocationUpdateDto? location = await _marketService.GetTenantLocationAsync();
                ViewBag.City = location?.City;
                ViewBag.District = location?.District;
            }

            // Zaten markette mi?
            bool alreadyListed = await _marketService.IsDeviceOnMarketAsync(deviceId);
            ViewBag.AlreadyListed = alreadyListed;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Add(MarketListingCreateDto model, string? city, string? district)
        {
            try
            {
                // Konum yoksa önce kaydet
                if (!string.IsNullOrWhiteSpace(city))
                {
                    bool hasLocation = await _marketService.HasTenantLocationAsync();
                    if (!hasLocation)
                    {
                        await _marketService.UpdateTenantLocationAsync(new TenantLocationUpdateDto
                        {
                            City = city,
                            District = district
                        });
                    }
                }

                int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
                int listingId = await _marketService.AddToMarketAsync(model, userId);

                TempData["Success"] = "Cihaz baþarýyla markete eklendi!";
                return RedirectToAction(nameof(MyListings));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Add), new { deviceId = model.DeviceId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Markete ekleme hatasý: DeviceId={DeviceId}", model.DeviceId);
                TempData["Error"] = "Bir hata oluþtu.";
                return RedirectToAction(nameof(Add), new { deviceId = model.DeviceId });
            }
        }

        // Ýlan Kaldýr

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Remove(int listingId, string? returnUrl)
        {
            try
            {
                await _marketService.RemoveFromMarketAsync(listingId);
                TempData["Success"] = "Ýlan marketten kaldýrýldý.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction(nameof(MyListings));
        }

        // Konum Güncelle

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> UpdateLocation(TenantLocationUpdateDto model)
        {
            try
            {
                await _marketService.UpdateTenantLocationAsync(model);
                TempData["Success"] = "Konum bilgileri güncellendi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(MyListings));
        }

        // Ýlaný tekrar aktifleþtir (satýþ iptali sonrasý)

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> ReactivateListing([FromBody] ReactivateListingRequest request)
        {
            try
            {
                if (request?.DeviceIds == null || request.DeviceIds.Count == 0)
                    return Json(new { success = false, message = "Geçersiz istek." });

                foreach (int deviceId in request.DeviceIds)
                {
                    await _marketService.ReactivateListingByDeviceIdAsync(deviceId);
                }

                return Json(new { success = true, message = "Market ilanlarý tekrar aktifleþtirildi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Market ilaný tekrar aktifleþtirme hatasý.");
                return Json(new { success = false, message = "Bir hata oluþtu." });
            }
        }
    }

    public class ReactivateListingRequest
    {
        public List<int> DeviceIds { get; set; } = [];
    }
}
