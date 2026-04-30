using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.Public;
using TT.Application.Services;

namespace TT.UI.Controllers
{
    [AllowAnonymous]
    public class PublicController : Controller
    {
        private readonly IPublicProductService _publicProductService;

        public PublicController(IPublicProductService publicProductService)
        {
            _publicProductService = publicProductService;
        }

        [HttpGet("/{tenantSlug}/urun/{barcodeNumber}")]
        public async Task<IActionResult> ProductDetail(string tenantSlug, string barcodeNumber)
        {
            PublicProductDto? product = await _publicProductService.GetProductBySlugAndBarcodeAsync(tenantSlug, barcodeNumber);

            if (product == null)
                return View("NotFound404");

            return View(product);
        }
    }
}
