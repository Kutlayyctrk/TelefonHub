using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace TT.UI.Controllers
{
    [AllowAnonymous]
    public class ShowcaseController : Controller
    {
        public IActionResult BarkodluSatis() => View();
        public IActionResult AkilliStok() => View();
        public IActionResult MusteriVadeli() => View();
        public IActionResult FinansalAnaliz() => View();
        public IActionResult AkilliTamir() => View();
        public IActionResult QRFiyat() => View();
        public IActionResult HerYerdenErisim() => View();
        public IActionResult EkipYonetimi() => View();
    }
}
