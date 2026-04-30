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
    public class NewDeviceController : Controller
    {
        private readonly IDeviceManager _deviceManager;
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDeviceModelManager _modelManager;
        private readonly IMarketService _marketService;
        private readonly ILogger<NewDeviceController> _logger;

        public NewDeviceController(
            IDeviceManager deviceManager,
            IDeviceBrandManager brandManager,
            IDeviceModelManager modelManager,
            IMarketService marketService,
            ILogger<NewDeviceController> logger)
        {
            _deviceManager = deviceManager;
            _brandManager = brandManager;
            _modelManager = modelManager;
            _marketService = marketService;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Sıfır Cihazlar";
            ViewData["Breadcrumb"] = "Sıfır Cihazlar";
            IEnumerable<DeviceReadDto> allDevices = await _deviceManager.GetAllAsync() ?? [];
            IEnumerable<DeviceReadDto> devices = allDevices.Where(d => !d.IsSecondHand).OrderByDescending(d => d.CreatedDate);
            IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync() ?? [];
            ViewBag.Brands = new SelectList(brands, "Id", "Name");
            ViewBag.MarketListingMap = await _marketService.GetActiveListingMapAsync();
            return View(devices);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Sıfır Cihaz";
            ViewData["Breadcrumb"] = "Sıfır Cihazlar / Yeni";
            IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync();
            ViewBag.Brands = new SelectList(brands, "Id", "Name");
           // Hazır renkler
           ViewBag.Colors = new List<string> { "Siyah", "Beyaz", "Kırmızı", "Lacivert", "Pembe", "Turuncu", "Gri", "Mor" };
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DeviceCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync();
                ViewBag.Brands = new SelectList(brands, "Id", "Name");
                return View(dto);
            }

            dto.IsSecondHand = false;
            dto.Condition = null;
            dto.Storage = null;

            try
            {
                await _deviceManager.CreateAsync(dto);
                TempData["Success"] = "Sıfır cihaz başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SubscriptionLimitException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Sıfır Cihaz Düzenle";
            ViewData["Breadcrumb"] = "Sıfır Cihazlar / Düzenle";
            DeviceReadDto? device = await _deviceManager.GetByIdAsync(id);
            if (device == null || device.IsSecondHand) return NotFound();

            DeviceUpdateDto dto = device.ToUpdateDto();
            ViewBag.BrandName = device.BrandName;
            ViewBag.ModelName = device.ModelName;
            ViewBag.BarcodeNumber = device.BarcodeNumber;
            ViewBag.PurchaseDate = device.CreatedDate;
           // Hazır renkler
           ViewBag.Colors = new List<string> { "Siyah", "Beyaz", "Kırmızı", "Lacivert", "Pembe", "Turuncu", "Gri", "Mor" };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DeviceUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                DeviceReadDto? existing = await _deviceManager.GetByIdAsync(dto.Id);
                if (existing != null)
                {
                    ViewBag.BrandName = existing.BrandName;
                    ViewBag.ModelName = existing.ModelName;
                    ViewBag.PurchaseDate = existing.CreatedDate;
                }
                return View(dto);
            }

            DeviceReadDto? device = await _deviceManager.GetByIdAsync(dto.Id);
            if (device == null) return NotFound();

            dto.BrandId = device.BrandId;
            dto.ModelId = device.ModelId;
            // IMEI'yi override etmiyoruz, kullanıcının güncellediği değeri alıyoruz.
            // dto.IMEI = device.IMEI; 
            dto.Condition = device.Condition;
            dto.Category = device.Category;
            dto.CustomModelName = device.CustomModelName;
            dto.PurchasePrice = device.PurchasePrice;
            dto.IsSecondHand = device.IsSecondHand;
            dto.HasInvoice = device.HasInvoice;
            dto.Storage = device.Storage;
            dto.BatteryPercentage = device.BatteryPercentage;
            dto.HasBox = device.HasBox;
            dto.DevicePhoto1Url = device.DevicePhoto1Url;
            dto.DevicePhoto2Url = device.DevicePhoto2Url;

            await _deviceManager.UpdateAsync(dto);
            TempData["Success"] = "Sıfır cihaz başarıyla güncellendi.";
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
    }
}
