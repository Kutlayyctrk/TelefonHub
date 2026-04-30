using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.DTOs.Purchase;
using TT.Application.DTOs.Supplier;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.UI.Helpers;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class PurchaseController : Controller
    {
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

        private static readonly Dictionary<string, byte[]> ImageMagicBytes = new()
        {
            { ".jpg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".jpeg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
            { ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 } }
        };
        private readonly IPurchaseService _purchaseService;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<PurchaseController> _logger;
        private readonly IImageService _imageService;
        private readonly ITenantResolver _tenantResolver;
        private readonly IDeviceModelManager _modelManager;
        private readonly IPartManager _partManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IAccessoryCategoryManager _accessoryCategoryManager;
        private readonly IPartCategoryManager _partCategoryManager;
        private readonly ISupplierManager _supplierManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly IDeviceManager _deviceManager;

        public PurchaseController(
            IPurchaseService purchaseService,
            IWebHostEnvironment env,
            ILogger<PurchaseController> logger,
            IImageService imageService,
            ITenantResolver tenantResolver,
            IDeviceModelManager modelManager,
            IPartManager partManager,
            IAccessoryManager accessoryManager,
            IAccessoryCategoryManager accessoryCategoryManager,
            IPartCategoryManager partCategoryManager,
            ISupplierManager supplierManager,
            IDropdownCacheService dropdownCache,
            IDeviceManager deviceManager)
        {
            _purchaseService = purchaseService;
            _env = env;
            _logger = logger;
            _imageService = imageService;
            _tenantResolver = tenantResolver;
            _modelManager = modelManager;
            _partManager = partManager;
            _accessoryManager = accessoryManager;
            _accessoryCategoryManager = accessoryCategoryManager;
            _partCategoryManager = partCategoryManager;
            _supplierManager = supplierManager;
            _dropdownCache = dropdownCache;
            _deviceManager = deviceManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int filterDays = 3)
        {
            ViewData["Title"] = "Alımlar";
            ViewData["Breadcrumb"] = "Alımlar";

            PurchaseIndexModel data = await _purchaseService.GetIndexModelAsync(filterDays);

            ViewBag.SupplierNames = data.SupplierNames;
            ViewBag.FilterDays = data.DaysFilter;

            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaidWithRate(int id, string rate)
        {
            try
            {
                string normalizedRate = (rate ?? "").Replace(',', '.');
                if (!decimal.TryParse(normalizedRate, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal parsedRate) || parsedRate <= 0)
                {
                    TempData["Error"] = "Geçerli bir kur değeri girmelisiniz.";
                    return RedirectToAction(nameof(Index));
                }

                await _purchaseService.MarkAsPaidWithRateAsync(id, parsedRate);
                TempData["Success"] = "Ödeme başarıyla yansıtıldı ve stok maliyetleri güncellendi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ödeme yansıtma hatası. PurchaseId={PurchaseId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İşlem sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Alım";
            ViewData["Breadcrumb"] = "Alım";

            JsonSerializerOptions jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            PurchaseCreateModel data = await _purchaseService.GetCreateModelAsync();

            ViewBag.BrandsJson = JsonSerializer.Serialize(
                data.Brands.Select(b => new { b.Id, b.Name }), jsonOptions);

            ViewBag.ModelsJson = JsonSerializer.Serialize(
                data.Models.Select(m => new { m.Id, m.Name, m.BrandId }), jsonOptions);

            ViewBag.SuppliersJson = JsonSerializer.Serialize(
                data.Suppliers.Select(s => new { s.Id, s.CompanyName, SupplierType = (int)s.SupplierType }), jsonOptions);

            ViewBag.AccCategoriesJson = JsonSerializer.Serialize(
                data.AccCategories.Select(c => new { c.Id, c.Name }), jsonOptions);

            ViewBag.AccessoriesJson = JsonSerializer.Serialize(
                data.Accessories.Select(a => new { a.Id, a.CategoryId, a.CategoryName, a.Name, a.StockQuantity, a.PurchasePrice, a.SalePrice }), jsonOptions);

            ViewBag.PartCategoriesJson = JsonSerializer.Serialize(
                data.PartCategories.Select(c => new { c.Id, c.Name }), jsonOptions);

            ViewBag.PartsJson = JsonSerializer.Serialize(
                data.Parts.Select(p => new { p.Id, p.CategoryId, p.CategoryName, p.Name, p.StockQuantity, p.PurchasePrice, p.SalePrice }), jsonOptions);

            ViewBag.HasUnpaidUsdPurchases = await _purchaseService.HasUnpaidUsdPurchasesAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PurchaseDevice(
            int? brandId, int? modelId, string imei, string condition,
            string purchasePrice, string? salePrice,
            string? customerName, string? customerPhone, string? customerIdNumber,
            string? notes, string? origin,
            bool hasInvoice, string? storage, int? batteryPercentage, bool hasBox,
            bool hasWarranty, DateTime? warrantyEndDate, string? color,
            IFormFile? devicePhoto1, IFormFile? devicePhoto2,
            bool isDeferred, DateTime? dueDate, string currency = "TL", string? exchangeRate = null)
        {
            try
            {
                decimal parsedPurchasePrice = ParseDecimalValue(purchasePrice);
                decimal? parsedSalePrice = !string.IsNullOrWhiteSpace(salePrice) ? ParseDecimalValue(salePrice) : null;

                decimal? parsedExchangeRate = null;
                if (!string.IsNullOrWhiteSpace(exchangeRate))
                {
                    string normalizedRate = exchangeRate.Replace(',', '.');
                    if (decimal.TryParse(normalizedRate, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal er))
                        parsedExchangeRate = er;
                }

                List<string> errors = new List<string>();
                if (string.IsNullOrWhiteSpace(customerName))
                    errors.Add("Satıcı adı soyadı boş olamaz.");
                if (string.IsNullOrWhiteSpace(customerPhone))
                    errors.Add("Satıcı telefon numarası boş olamaz.");
                if (!brandId.HasValue || brandId <= 0)
                    errors.Add("Marka seçilmelidir.");
                if (!modelId.HasValue || modelId <= 0)
                    errors.Add("Model seçilmelidir.");
                if (!string.IsNullOrWhiteSpace(imei))
                {
                    if (imei.Length > 20 || !imei.All(char.IsDigit))
                        errors.Add("IMEI en fazla 20 haneli ve sadece rakam olmalıdır.");
                }
                if (string.IsNullOrWhiteSpace(condition))
                    errors.Add("Cihaz durumu seçilmelidir.");
                if (string.IsNullOrWhiteSpace(storage))
                    errors.Add("Hafıza seçilmelidir.");
                if (!batteryPercentage.HasValue)
                    errors.Add("Pil sağlığı zorunludur.");
                else if (batteryPercentage < 0 || batteryPercentage > 100)
                    errors.Add("Pil sağlığı 0 ile 100 arasında olmalıdır.");
                if (parsedPurchasePrice < 0)
                    errors.Add("Alış fiyatı negatif olamaz.");
                if (isDeferred && !dueDate.HasValue)
                    errors.Add("Vadeli alımda vade tarihi zorunludur.");
                if (currency == "USD" && !isDeferred && (!parsedExchangeRate.HasValue || parsedExchangeRate.Value <= 0))
                    errors.Add("Dolar ile peşin alımda geçerli bir dolar kuru girilmelidir.");
                if (errors.Count > 0)
                {
                    TempData["Error"] = string.Join(" ", errors);
                    return RedirectToAction(nameof(Create));
                }

                int tenantId = _tenantResolver.GetCurrentTenantId();

                string? devPhoto1Url = await _imageService.SaveImageAsWebPAsync(tenantId, devicePhoto1, "purchase-devices");
                string? devPhoto2Url = await _imageService.SaveImageAsWebPAsync(tenantId, devicePhoto2, "purchase-devices");

                PurchaseDeviceRequest request = new PurchaseDeviceRequest
                {
                    DeviceDto = new DeviceCreateDto
                    {
                        BrandId = brandId,
                        ModelId = modelId,
                        IMEI = imei,
                        Condition = condition,
                        Origin = origin,
                        Color = color,
                        PurchasePrice = parsedPurchasePrice,
                        SalePrice = parsedSalePrice ?? 0,
                        HasInvoice = hasInvoice,
                        Storage = storage,
                        BatteryPercentage = batteryPercentage,
                        HasBox = hasBox,
                        HasWarranty = hasWarranty,
                        WarrantyEndDate = warrantyEndDate,
                        DevicePhoto1Url = devPhoto1Url,
                        DevicePhoto2Url = devPhoto2Url,
                        SellerName = customerName,
                        SellerPhone = customerPhone,
                        SellerIdNumber = customerIdNumber
                    },
                    Notes = notes,
                    PurchasePrice = parsedPurchasePrice,
                    SalePrice = parsedSalePrice,
                    IsDeferred = isDeferred,
                    DueDate = dueDate,
                    Currency = currency,
                    ExchangeRate = parsedExchangeRate,
                    CustomerName = customerName,
                    CustomerPhone = customerPhone,
                    CustomerIdNumber = customerIdNumber
                };

                PurchaseDeviceResult result = await _purchaseService.PurchaseDeviceAsync(request);
                TempData["Success"] = result.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cihaz alımı hatası");
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Cihaz alımı sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }

            return RedirectToAction(nameof(Create));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PurchaseStock(
            int? supplierId, string itemType, string? invoiceNumber, string? notes,
            int[] itemIds, int[] quantities, string[] unitCosts, string[] salePrices, string[] itemTypes,
            int[] deviceBrandIds, int[] deviceModelIds, string[] deviceCategories, string[] deviceCustomModelNames, int[] deviceQuantities, string[] deviceUnitCosts,
            string[] deviceStorages,
            bool isDeferred, DateTime? dueDate, string currency = "TL", string? exchangeRate = null)
        {
            try
            {
                decimal? parsedExchangeRate = null;
                if (!string.IsNullOrWhiteSpace(exchangeRate))
                {
                    string normalizedRate = exchangeRate.Replace(',', '.');
                    if (decimal.TryParse(normalizedRate, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal er))
                        parsedExchangeRate = er;
                }

                bool hasStockItems = itemIds != null && itemIds.Length > 0;
                bool hasDeviceItems = deviceBrandIds != null && deviceBrandIds.Length > 0;
                if (!hasStockItems && !hasDeviceItems)
                {
                    TempData["Error"] = "En az bir ürün eklemelisiniz.";
                    return RedirectToAction(nameof(Create));
                }

                if (isDeferred && !dueDate.HasValue)
                {
                    TempData["Error"] = "Vadeli alımda vade tarihi zorunludur.";
                    return RedirectToAction(nameof(Create));
                }

                if (currency == "USD" && !isDeferred && (!parsedExchangeRate.HasValue || parsedExchangeRate.Value <= 0))
                {
                    TempData["Error"] = "Dolar ile peşin alımda geçerli bir dolar kuru girilmelidir.";
                    return RedirectToAction(nameof(Create));
                }

                decimal[] parsedUnitCosts = ParsePriceArray(unitCosts);
                decimal[] parsedSalePrices = ParsePriceArray(salePrices);
                decimal[] parsedDeviceUnitCosts = ParsePriceArray(deviceUnitCosts);

                PurchaseStockRequest request = new PurchaseStockRequest
                {
                    SupplierId = supplierId,
                    ItemType = itemType,
                    InvoiceNumber = invoiceNumber,
                    Notes = notes,
                    ItemIds = itemIds,
                    Quantities = quantities,
                    UnitCosts = parsedUnitCosts,
                    SalePrices = parsedSalePrices,
                    ItemTypes = itemTypes,
                    DeviceBrandIds = deviceBrandIds,
                    DeviceModelIds = deviceModelIds,
                    DeviceCategories = deviceCategories,
                    DeviceCustomModelNames = deviceCustomModelNames,
                    DeviceQuantities = deviceQuantities,
                    DeviceUnitCosts = parsedDeviceUnitCosts,
                    DeviceStorages = deviceStorages,
                    IsDeferred = isDeferred,
                    DueDate = dueDate,
                    Currency = currency,
                    ExchangeRate = parsedExchangeRate
                };

                PurchaseStockResult result = await _purchaseService.PurchaseStockAsync(request);

                if (result.Success)
                    TempData["Success"] = result.Message;
                else
                    TempData["Error"] = result.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Stok alımı hatası");
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Stok alımı sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }

            return RedirectToAction(nameof(Create));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PurchaseBulkDevice([FromForm] PurchaseBulkDeviceRequest request)
        {
            try
            {
                if (request.Items == null || request.Items.Count == 0)
                {
                    return Json(new { success = false, message = "En az bir cihaz eklemelisiniz." });
                }

                int tenantId = _tenantResolver.GetCurrentTenantId();

                foreach (var item in request.Items)
                {
                    // Map files to individual items
                    item.DeviceDto.DevicePhoto1Url = await _imageService.SaveImageAsWebPAsync(tenantId, item.DevicePhoto1, "purchase-devices");
                    item.DeviceDto.DevicePhoto2Url = await _imageService.SaveImageAsWebPAsync(tenantId, item.DevicePhoto2, "purchase-devices");
                    item.DeviceDto.IdentityFrontPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, item.IdentityFrontPhoto, "identity-photos");
                    item.DeviceDto.IdentityBackPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, item.IdentityBackPhoto, "identity-photos");
                    
                    // Link to customer info from the request
                    item.DeviceDto.SellerName = request.CustomerName;
                    item.DeviceDto.SellerPhone = request.CustomerPhone;
                    item.DeviceDto.SellerIdNumber = request.CustomerIdNumber;
                    item.DeviceDto.SellerAddress = request.CustomerAddress;
                }

                PurchaseDeviceResult result = await _purchaseService.PurchaseBulkDeviceAsync(request);
                return Json(new { success = result.Success, message = result.Message, purchaseId = result.PurchaseId, deviceIds = result.DeviceIds });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PurchaseBulkDevice Error");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Toplu cihaz alımı sırasında bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PurchaseBulkNewDevice([FromForm] PurchaseBulkNewDeviceRequest request)
        {
            try
            {
                if (request.Items == null || request.Items.Count == 0)
                {
                    return Json(new { success = false, message = "En az bir cihaz eklemelisiniz." });
                }

                PurchaseDeviceResult result = await _purchaseService.PurchaseBulkNewDeviceAsync(request);
                return Json(new { success = result.Success, message = result.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PurchaseBulkNewDevice Error");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Toplu sıfır cihaz alımı sırasında bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Receipt(string deviceIds)
        {
            ViewData["Title"] = "Alım Tutanağı";
            ViewData["Breadcrumb"] = "Alım Tutanağı";

            if (string.IsNullOrWhiteSpace(deviceIds))
                return RedirectToAction(nameof(Create));

            string[] idParts = deviceIds.Split(',', StringSplitOptions.RemoveEmptyEntries);
            List<DeviceReadDto> devices = new();

            foreach (string idStr in idParts)
            {
                if (int.TryParse(idStr.Trim(), out int id))
                {
                    DeviceReadDto? device = await _deviceManager.GetByIdAsync(id);
                    if (device != null)
                        devices.Add(device);
                }
            }

            if (devices.Count == 0)
                return RedirectToAction(nameof(Create));

            string? companyName = User.FindFirst(TT.Domain.Constants.ClaimConstants.CompanyName)?.Value;
            ViewBag.CompanyName = companyName ?? "İşletme";

            Response.Headers.ContentType = "text/html; charset=utf-8";
            return View(devices);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickModel(int brandId, string modelName)
        {
            try
            {
                if (brandId <= 0 || string.IsNullOrWhiteSpace(modelName))
                    return Json(new { success = false, message = "Marka ve model adı zorunludur." });

                DeviceModelCreateDto dto = new DeviceModelCreateDto
                {
                    BrandId = brandId,
                    Name = modelName.Trim()
                };
                DeviceModelReadDto created = await _modelManager.CreateAsync(dto);

                return Json(new { success = true, id = created.Id, name = created.Name, brandId = created.BrandId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickModel hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Model eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickAccessoryCategory(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                    return Json(new { success = false, message = "Kategori adı zorunludur." });

                var dto = new AccessoryCategoryCreateDto { Name = name.Trim() };
                var created = await _accessoryCategoryManager.CreateAsync(dto);

                return Json(new { success = true, id = created.Id, name = created.Name });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickAccessoryCategory hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Kategori eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickPartCategory(string name)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(name))
                    return Json(new { success = false, message = "Kategori adı zorunludur." });

                var dto = new PartCategoryCreateDto { Name = name.Trim() };
                var created = await _partCategoryManager.CreateAsync(dto);

                return Json(new { success = true, id = created.Id, name = created.Name });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickPartCategory hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Kategori eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickAccessory(int categoryId, string name)
        {
            try
            {
                if (categoryId <= 0 || string.IsNullOrWhiteSpace(name))
                    return Json(new { success = false, message = "Kategori ve aksesuar adı zorunludur." });

                var dto = new AccessoryCreateDto
                {
                    CategoryId = categoryId,
                    Name = name.Trim(),
                    StockQuantity = 0,
                    PurchasePrice = 0,
                    SalePrice = 0,
                    MinStockLevel = 0
                };
                var created = await _accessoryManager.CreateAsync(dto);

                return Json(new { success = true, id = created.Id, name = created.Name, categoryId = created.CategoryId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickAccessory hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Aksesuar eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickPart(int categoryId, string name)
        {
            try
            {
                if (categoryId <= 0 || string.IsNullOrWhiteSpace(name))
                    return Json(new { success = false, message = "Kategori ve parça adı zorunludur." });

                var dto = new PartCreateDto
                {
                    CategoryId = categoryId,
                    Name = name.Trim(),
                    StockQuantity = 0,
                    PurchasePrice = 0,
                    MinStockLevel = 0
                };
                var created = await _partManager.CreateAsync(dto);

                return Json(new { success = true, id = created.Id, name = created.Name, categoryId = created.CategoryId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickPart hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Parça eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickSupplier(string companyName, string? contactPerson, string? phone, SupplierType supplierType = SupplierType.Both)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(companyName))
                    return Json(new { success = false, message = "Firma adı zorunludur." });

                var dto = new SupplierCreateDto
                {
                    CompanyName = companyName.Trim(),
                    ContactPerson = contactPerson?.Trim() ?? "-",
                    Phone = phone?.Trim() ?? "-",
                    SupplierType = supplierType
                };
                var created = await _supplierManager.CreateAsync(dto);

                // Invalidate cache
                int tenantId = _tenantResolver.GetCurrentTenantId();
                _dropdownCache.Invalidate(DropdownCacheKeys.Suppliers(tenantId));

                return Json(new { success = true, id = created.Id, companyName = created.CompanyName, supplierType = (int)created.SupplierType });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateQuickSupplier hatası");
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Tedarikçi eklenirken bir hata oluştu, lütfen tekrar deneyin.";
                return Json(new { success = false, message = msg });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            ViewData["Title"] = "Alım Detayı";
            ViewData["Breadcrumb"] = "Alımlar / Detay";

            var purchase = await _purchaseService.GetByIdAsync(id);
            if (purchase == null)
                return NotFound();

            // Resolve item names for display
            var itemNames = await _purchaseService.ResolveItemNamesAsync(purchase.PurchaseItems);
            ViewBag.ItemNames = itemNames;

            return View(purchase);
        }
        [HttpGet]
        public async Task<IActionResult> EditPurchase(int id)
        {
            ViewData["Title"] = "Al\u0131m D\u00fczenleme";
            ViewData["Breadcrumb"] = "Al\u0131mlar / D\u00fczenleme";

            var purchase = await _purchaseService.GetByIdAsync(id);
            if (purchase == null)
                return NotFound();

            var itemNames = await _purchaseService.ResolveItemNamesAsync(purchase.PurchaseItems);
            ViewBag.ItemNames = itemNames;
            ViewBag.Accessories = await _accessoryManager.GetAllAsync() ?? [];
            ViewBag.Parts = await _partManager.GetAllAsync() ?? [];

            return View(purchase);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPurchase(int id, string? invoiceNumber, string? notes, string? exchangeRate,
            int[]? piIds, int[]? piQuantities, string[]? piUnitPrices,
            string[]? newTypes, int[]? newItemIds, int[]? newQuantities, string[]? newUnitPrices)
        {
            try
            {
                decimal? parsedExchangeRate = null;
                if (!string.IsNullOrWhiteSpace(exchangeRate))
                {
                    string normalizedRate = exchangeRate.Replace(',', '.');
                    if (decimal.TryParse(normalizedRate, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal er))
                        parsedExchangeRate = er;
                }

                await _purchaseService.UpdatePurchaseDetailsAsync(id, invoiceNumber, notes, parsedExchangeRate);

                if (piIds != null && piIds.Length > 0 && piQuantities != null && piUnitPrices != null)
                {
                    decimal[] parsedPrices = ParsePriceArray(piUnitPrices);
                    
                    // Parse new items if any
                    decimal[]? parsedNewPrices = null;
                    if (newUnitPrices != null)
                        parsedNewPrices = ParsePriceArray(newUnitPrices);

                    await _purchaseService.UpdatePurchaseItemsAsync(id, piIds, piQuantities, parsedPrices,
                        newTypes, newItemIds, newQuantities, parsedNewPrices);
                }
                else if (newTypes != null && newTypes.Length > 0)
                {
                     // Case where all existing items are deleted but new ones are added
                     decimal[] parsedNewPrices = ParsePriceArray(newUnitPrices);
                     await _purchaseService.UpdatePurchaseItemsAsync(id, new int[0], new int[0], new decimal[0],
                         newTypes, newItemIds, newQuantities, parsedNewPrices);
                }

                TempData["Success"] = "Al\u0131m bilgileri ba\u015far\u0131yla g\u00fcncellendi.";
                return RedirectToAction(nameof(Detail), new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Alım güncelleme hatası. PurchaseId={PurchaseId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Güncelleme sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(EditPurchase), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _purchaseService.DeletePurchaseAsync(id);
                TempData["Success"] = "Al\u0131m kayd\u0131 ba\u015far\u0131yla silindi ve stoklar geri \u00e7ekildi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Alım silme hatası. PurchaseId={PurchaseId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Silme işlemi sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelPurchase(int id, string? cancellationReason)
        {
            try
            {
                string reason = string.IsNullOrWhiteSpace(cancellationReason) ? "Sebep belirtilmedi." : cancellationReason.Trim();
                await _purchaseService.CancelPurchaseAsync(id, reason);
                TempData["Success"] = "Alım başarıyla iptal edildi ve stoklar geri çekildi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Alım iptal hatası. PurchaseId={PurchaseId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İptal işlemi sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevertCancelPurchase(int id)
        {
            try
            {
                await _purchaseService.RevertPurchaseCancellationAsync(id);
                TempData["Success"] = "Alım iptali başarıyla geri çekildi ve stoklar tekrar eklendi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Alım iptali geri çekme hatası. PurchaseId={PurchaseId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İşlem sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> LookupDeviceByImei(string imei)
        {
            if (string.IsNullOrWhiteSpace(imei))
                return Json(new { found = false });

            string normalized = imei.Trim();
            IEnumerable<DeviceReadDto> all = await _deviceManager.GetAllAsync();
            DeviceReadDto? device = all
                .Where(d => d.IsSecondHand && !string.IsNullOrEmpty(d.IMEI))
                .OrderByDescending(d => d.CreatedDate)
                .FirstOrDefault(d => string.Equals(d.IMEI, normalized, StringComparison.OrdinalIgnoreCase));

            if (device == null)
                return Json(new { found = false });

            DeviceReadDto? lastSoldDevice = all
                .Where(d => !string.IsNullOrEmpty(d.IMEI)
                    && string.Equals(d.IMEI, normalized, StringComparison.OrdinalIgnoreCase)
                    && d.SoldDate.HasValue)
                .OrderByDescending(d => d.SoldDate)
                .FirstOrDefault();

            return Json(new
            {
                found = true,
                brandId = device.BrandId,
                modelId = device.ModelId,
                brandName = device.BrandName,
                modelName = device.ModelName,
                storage = device.Storage,
                color = device.Color,
                condition = device.Condition,
                batteryPercentage = device.BatteryPercentage,
                hasInvoice = device.HasInvoice,
                hasBox = device.HasBox,
                hasWarranty = device.HasWarranty,
                warrantyEndDate = device.WarrantyEndDate?.ToString("yyyy-MM-dd"),
                origin = device.Origin,
                lastSoldDate = lastSoldDevice?.SoldDate?.ToString("dd.MM.yyyy"),
                lastSoldPrice = lastSoldDevice?.SalePrice
            });
        }

        private decimal[] ParsePriceArray(string[]? priceStrings)
        {
            if (priceStrings == null) return new decimal[0];
            decimal[] prices = new decimal[priceStrings.Length];
            for (int i = 0; i < priceStrings.Length; i++)
            {
                string normalized = (priceStrings[i] ?? "0").Replace(',', '.');
                if (!decimal.TryParse(normalized, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal p))
                    p = 0;
                prices[i] = p;
            }
            return prices;
        }

        private static decimal ParseDecimalValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return 0;
            string normalized = value.Replace(',', '.');
            return decimal.TryParse(normalized, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal result) ? result : 0;
        }
    }
}
