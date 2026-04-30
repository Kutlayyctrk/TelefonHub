using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.Managers;
using TT.Application.Services;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    public class DeviceModelController : Controller
    {
        private readonly IDeviceModelManager _modelManager;
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<DeviceModelController> _logger;

        public DeviceModelController(
            IDeviceModelManager modelManager,
            IDeviceBrandManager brandManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<DeviceModelController> logger)
        {
            _modelManager = modelManager;
            _brandManager = brandManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Cihaz Modelleri";
            ViewData["Breadcrumb"] = "Modeller";
            IEnumerable<DeviceModelReadDto>? models = await _modelManager.GetAllAsync();
            int tenantId = _tenantResolver.GetCurrentTenantId();
            IEnumerable<DeviceBrandReadDto> brands = await _dropdownCache.GetOrLoadAsync(
                DropdownCacheKeys.DeviceBrands(tenantId), () => _brandManager.GetAllAsync());
            ViewBag.BrandList = brands;
            return View(models);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Model";
            ViewData["Breadcrumb"] = "Modeller / Yeni";
            await PopulateBrands();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DeviceModelCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateBrands();
                return View(dto);
            }
            await _modelManager.CreateAsync(dto);
            InvalidateModelCaches();
            TempData["Success"] = "Model başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Model Düzenle";
            ViewData["Breadcrumb"] = "Modeller / Düzenle";
            DeviceModelReadDto? model = await _modelManager.GetByIdAsync(id);
            if (model == null) return NotFound();
            await PopulateBrands();
            DeviceModelUpdateDto? dto = new DeviceModelUpdateDto { Id = model.Id, BrandId = model.BrandId, Name = model.Name };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DeviceModelUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateBrands();
                return View(dto);
            }
            await _modelManager.UpdateAsync(dto);
            InvalidateModelCaches();
            TempData["Success"] = "Model başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _modelManager.DeleteAsync(new DeviceModelDeleteDto { Id = id });
            InvalidateModelCaches();
            TempData["Success"] = "Model başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetByBrand(int brandId)
        {
            IEnumerable<DeviceModelReadDto>? allModels = await _modelManager.GetAllAsync();
            IEnumerable<object> filtered = allModels.Where(m => m.BrandId == brandId)
                                    .Select(m => new { m.Id, m.Name });
            return Json(filtered);
        }

        private async Task PopulateBrands()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            IEnumerable<DeviceBrandReadDto> brands = await _dropdownCache.GetOrLoadAsync(
                DropdownCacheKeys.DeviceBrands(tenantId), () => _brandManager.GetAllAsync());
            ViewBag.Brands = new SelectList(brands, "Id", "Name");
        }

        private void InvalidateModelCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.DeviceModels(tenantId));
        }
    }
}
