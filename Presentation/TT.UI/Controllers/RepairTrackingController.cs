using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Services;

namespace TT.UI.Controllers
{
    [AllowAnonymous]
    public class RepairTrackingController : Controller
    {
        private readonly IPublicRepairTrackingService _trackingService;

        public RepairTrackingController(IPublicRepairTrackingService trackingService)
        {
            _trackingService = trackingService;
        }

        [HttpGet]
        [Route("t/{trackingNumber}")]
        public IActionResult Index(string trackingNumber)
        {
            ViewData["HideNavAndSidebar"] = true;
            ViewData["HideFooter"] = true;
            ViewData["Title"] = "Tamir Takip";
            ViewBag.TrackingNumber = trackingNumber;
            return View();
        }

        [HttpPost]
        [Route("t/{trackingNumber}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string trackingNumber, string lastFourDigits)
        {
            ViewData["HideNavAndSidebar"] = true;
            ViewData["HideFooter"] = true;
            ViewData["Title"] = "Tamir Takip";
            ViewBag.TrackingNumber = trackingNumber;

            if (string.IsNullOrWhiteSpace(lastFourDigits) || lastFourDigits.Length != 4 || !lastFourDigits.All(char.IsDigit))
            {
                ViewBag.Error = "L\u00fctfen telefon numaran\u0131z\u0131n son 4 hanesini do\u011fru giriniz.";
                return View();
            }

            var repair = await _trackingService.GetRepairByTrackingAsync(trackingNumber, lastFourDigits);
            if (repair == null)
            {
                ViewBag.Error = "Tamir kayd\u0131 bulunamad\u0131. Takip numaras\u0131n\u0131 ve telefon numaran\u0131z\u0131n son 4 hanesini kontrol ediniz.";
                return View();
            }

            return View(repair);
        }
    }
}
