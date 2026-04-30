using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.Services;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class CancellationController : Controller
    {
        private readonly ICancellationService _cancellationService;
        private readonly ILogger<CancellationController> _logger;

        public CancellationController(ICancellationService cancellationService, ILogger<CancellationController> logger)
        {
            _cancellationService = cancellationService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "\u0130ptaller";
            ViewData["Breadcrumb"] = "Ma\u011faza Y\u00f6netimi / \u0130ptaller";

            try
            {
                var model = await _cancellationService.GetAllCancellationsAsync();
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "\u0130ptaller sayfas\u0131 y\u00fcklenirken hata olu\u015ftu.");
                TempData["Error"] = "\u0130ptaller y\u00fcklenirken bir hata olu\u015ftu.";
                return View(new TT.Application.DTOs.Cancellation.AllCancellationsViewModel());
            }
        }
    }
}
