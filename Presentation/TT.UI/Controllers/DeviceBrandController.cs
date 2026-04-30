using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.Managers;
using TT.Application.Services;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    public class DeviceBrandController : Controller
    {
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDeviceModelManager _modelManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<DeviceBrandController> _logger;

        public DeviceBrandController(
            IDeviceBrandManager brandManager,
            IDeviceModelManager modelManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<DeviceBrandController> logger)
        {
            _brandManager = brandManager;
            _modelManager = modelManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Cihaz Markaları";
            ViewData["Breadcrumb"] = "Markalar";
            IEnumerable<DeviceBrandReadDto>? brands = await _brandManager.GetAllAsync();
            IEnumerable<DeviceModelReadDto>? models = await _modelManager.GetAllAsync();
            ViewBag.ModelCounts = models.GroupBy(m => m.BrandId).ToDictionary(g => g.Key, g => g.Count());
            return View(brands);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Marka";
            ViewData["Breadcrumb"] = "Markalar / Yeni";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DeviceBrandCreateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _brandManager.CreateAsync(dto);
            InvalidateBrandCaches();
            TempData["Success"] = "Marka başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Marka Düzenle";
            ViewData["Breadcrumb"] = "Markalar / Düzenle";
            DeviceBrandReadDto? brand = await _brandManager.GetByIdAsync(id);
            if (brand == null) return NotFound();
            DeviceBrandUpdateDto? dto = new DeviceBrandUpdateDto { Id = brand.Id, Name = brand.Name };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DeviceBrandUpdateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _brandManager.UpdateAsync(dto);
            InvalidateBrandCaches();
            TempData["Success"] = "Marka başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _brandManager.DeleteAsync(new DeviceBrandDeleteDto { Id = id });
            InvalidateBrandCaches();
            TempData["Success"] = "Marka başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        private void InvalidateBrandCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.DeviceBrands(tenantId));
        }
    }
}
