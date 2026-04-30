using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Application.Authorization;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Device;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Domain.Exceptions;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class SecondHandDeviceController : Controller
    {
        private readonly IDeviceManager _deviceManager;
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDeviceModelManager _modelManager;
        private readonly ITenantResolver _tenantResolver;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<SecondHandDeviceController> _logger;
        private readonly IImageService _imageService;
        private readonly IMarketService _marketService;

        public SecondHandDeviceController(
            IDeviceManager deviceManager,
            IDeviceBrandManager brandManager,
            IDeviceModelManager modelManager,
            ITenantResolver tenantResolver,
            IWebHostEnvironment env,
            ILogger<SecondHandDeviceController> logger,
            IImageService imageService,
            IMarketService marketService)
        {
            _deviceManager = deviceManager;
            _brandManager = brandManager;
            _modelManager = modelManager;
            _tenantResolver = tenantResolver;
            _env = env;
            _logger = logger;
            _imageService = imageService;
            _marketService = marketService;
        }

        public async Task<IActionResult> Index(string? filter = null)
        {
            ViewData["Title"] = "2. El Cihazlar";
            ViewData["Breadcrumb"] = "2. El Cihazlar";
            IEnumerable<DeviceReadDto> allDevices = await _deviceManager.GetAllAsync() ?? [];
            IEnumerable<DeviceReadDto> devices = allDevices.Where(d => d.IsSecondHand).OrderByDescending(d => d.CreatedDate);

            if (!string.IsNullOrEmpty(filter))
            {
                devices = filter switch
                {
                    "missingbarcode" => devices.Where(d => string.IsNullOrEmpty(d.BarcodeNumber)),
                    "missingprice" => devices.Where(d => d.SalePrice <= 0),
                    _ => devices
                };
                ViewBag.IsFiltered = true;
            }

            IEnumerable<DeviceBrandReadDto>? brands = await _brandManager.GetAllAsync();
            ViewBag.Brands = new SelectList(brands, "Id", "Name");
            ViewBag.MarketListingMap = await _marketService.GetActiveListingMapAsync();

            return View(devices);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Cihaz Düzenle";
            ViewData["Breadcrumb"] = "Cihazlar / Düzenle";
            DeviceReadDto? device = await _deviceManager.GetByIdAsync(id);
            if (device == null) return NotFound();
            await PopulateDropdowns();
            DeviceUpdateDto? dto = device.ToUpdateDto();
            ViewBag.BrandName = device.BrandName;
            ViewBag.ModelName = device.ModelName;
            ViewBag.BarcodeNumber = device.BarcodeNumber;
            ViewBag.PurchaseDate = device.CreatedDate;
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DeviceUpdateDto dto, IFormFile? devicePhoto1, IFormFile? devicePhoto2)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                DeviceReadDto? existing = await _deviceManager.GetByIdAsync(dto.Id);
                if (existing != null)
                {
                    ViewBag.BrandName = existing.BrandName;
                    ViewBag.ModelName = existing.ModelName;
                    ViewBag.PurchaseDate = existing.CreatedDate;
                    ViewBag.BarcodeNumber = existing.BarcodeNumber;
                }
                return View(dto);
            }

            // Preserve purchase-time immutable fields from database
            DeviceReadDto? device = await _deviceManager.GetByIdAsync(dto.Id);
            if (device == null) return NotFound();

            dto.PurchasePrice = device.PurchasePrice;
            int tenantId = _tenantResolver.GetCurrentTenantId();
            
            dto.DevicePhoto1Url = devicePhoto1 != null 
                ? await _imageService.SaveImageAsWebPAsync(tenantId, devicePhoto1, "purchase-devices") 
                : device.DevicePhoto1Url;
            dto.DevicePhoto2Url = devicePhoto2 != null 
                ? await _imageService.SaveImageAsWebPAsync(tenantId, devicePhoto2, "purchase-devices") 
                : device.DevicePhoto2Url;

            await _deviceManager.UpdateAsync(dto);
            TempData["Success"] = "Cihaz başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _deviceManager.DeleteAsync(new DeviceDeleteDto { Id = id });
                TempData["Success"] = "Cihaz başarıyla pasife alındı.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns()
        {
            IEnumerable<DeviceBrandReadDto>? brands = await _brandManager.GetAllAsync();
            IEnumerable<DeviceModelReadDto>? models = await _modelManager.GetAllAsync();
            ViewBag.Brands = new SelectList(brands, "Id", "Name");
            ViewBag.Models = new SelectList(models, "Id", "Name");
        }

    }
}
