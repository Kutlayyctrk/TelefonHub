using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Text.Json;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.Customer;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.Sale;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Constants;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer, TenantRole.SatisPersoneli)]
    public class SalesController : Controller
    {
        private readonly ISaleService _saleService;
        private readonly IAccessoryManager _accessoryManager;
        private readonly ITeamService _teamService;
        private readonly IQuickSaleAccessoryService _quickSaleService;
        private readonly IMarketService _marketService;
        private readonly ILogger<SalesController> _logger;

        public SalesController(ISaleService saleService, IAccessoryManager accessoryManager, ITeamService teamService, IQuickSaleAccessoryService quickSaleService, IMarketService marketService, ILogger<SalesController> logger)
        {
            _saleService = saleService;
            _accessoryManager = accessoryManager;
            _teamService = teamService;
            _quickSaleService = quickSaleService;
            _marketService = marketService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Satış";
            ViewData["Breadcrumb"] = "Satış";

            JsonSerializerOptions jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

            SaleCreateViewModel viewModel = await _saleService.GetCreateViewModelAsync();

            ViewBag.DevicesJson = JsonSerializer.Serialize(
                viewModel.Devices.Where(d => !d.IsSold).Select(d => new
                {
                    d.Id,
                    d.BrandId,
                    d.BrandName,
                    d.ModelId,
                    d.ModelName,
                    d.IMEI,
                    d.Condition,
                    d.PurchasePrice,
                    d.AdditionalCost,
                    d.SalePrice,
                    d.IsSecondHand,
                    d.BarcodeNumber
                }), jsonOptions);

            ViewBag.BrandsJson = JsonSerializer.Serialize(
                viewModel.Brands.Select(b => new { b.Id, b.Name }), jsonOptions);

            ViewBag.ModelsJson = JsonSerializer.Serialize(
                viewModel.Models.Select(m => new { m.Id, m.Name }), jsonOptions);

            ViewBag.CategoriesJson = JsonSerializer.Serialize(
                viewModel.Categories.Select(c => new { c.Id, c.Name }), jsonOptions);

            ViewBag.AccessoriesJson = JsonSerializer.Serialize(
                viewModel.Accessories.Where(a => a.StockQuantity > 0).Select(a => new
                {
                    a.Id,
                    a.CategoryId,
                    a.CategoryName,
                    a.Name,
                    a.StockQuantity,
                    a.PurchasePrice,
                    a.SalePrice,
                    a.BarcodeNumber
                }), jsonOptions);

            // Quick sale accessory chips
            string tenantIdClaimQs = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            if (int.TryParse(tenantIdClaimQs, out int tenantIdQs) && tenantIdQs > 0)
            {
                var chips = await _quickSaleService.GetChipsForSalesPageAsync(tenantIdQs);
                ViewBag.QuickSaleChipsJson = JsonSerializer.Serialize(chips.Select(c => new
                {
                    c.AccessoryId,
                    c.Name,
                    c.SalePrice,
                    c.StockQuantity,
                    c.CategoryId,
                    c.CategoryName,
                    c.PurchasePrice,
                    c.DisplayOrder
                }), jsonOptions);
            }
            else
            {
                ViewBag.QuickSaleChipsJson = "[]";
            }

            // Staff list for assignment dropdown
            string tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            if (int.TryParse(tenantIdClaim, out int tenantId) && tenantId > 0)
            {
                TeamManageDto teamData = await _teamService.GetTeamDataAsync(tenantId);
                var staffMembers = teamData.Members.Select(m => new { m.UserId, m.FullName, m.StaffNumber }).ToList();
                ViewBag.StaffJson = JsonSerializer.Serialize(staffMembers, jsonOptions);
                ViewBag.StaffCount = staffMembers.Count;
            }
            else
            {
                ViewBag.StaffJson = "[]";
                ViewBag.StaffCount = 0;
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SearchCustomers(string q)
        {
            IEnumerable<CustomerReadDto> results = await _saleService.SearchCustomersAsync(q);
            return Json(results.Take(10).Select(c => new { c.Id, c.FullName, c.PhoneNumber }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SellCart([FromBody] CartSaleRequest request)
        {
            if (request == null || (request.Devices.Count == 0 && request.Accessories.Count == 0))
            {
                return Json(new { success = false, message = "Sepet boş." });
            }

            List<string> errors = new List<string>();

            if (request.StaffId == null || request.StaffId <= 0)
            {
                return Json(new { success = false, message = "Satış personeli seçimi zorunludur." });
            }

            for (int i = 0; i < request.Devices.Count; i++)
            {
                if (request.Devices[i].DeviceId <= 0) errors.Add($"Cihaz #{i + 1}: Geçersiz cihaz.");
                if (request.Devices[i].SalePrice < 0) errors.Add($"Cihaz #{i + 1}: Satış fiyatı negatif olamaz.");
            }
            for (int i = 0; i < request.Accessories.Count; i++)
            {
                if (request.Accessories[i].AccessoryId <= 0) errors.Add($"Aksesuar #{i + 1}: Geçersiz aksesuar.");
                if (request.Accessories[i].Quantity <= 0) errors.Add($"Aksesuar #{i + 1}: Miktar en az 1 olmalıdır.");
                if (request.Accessories[i].SalePrice < 0) errors.Add($"Aksesuar #{i + 1}: Satış fiyatı negatif olamaz.");
            }
            if (errors.Count > 0)
            {
                return Json(new { success = false, message = string.Join(" | ", errors) });
            }

            string tenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value ?? "0";
            int tenantRoleInt = int.TryParse(tenantRoleClaim, out int parsed) ? parsed : 0;
            TenantRole userRoles = (TenantRole)tenantRoleInt;
            bool isYonetici = User.IsInRole(RoleConstants.SuperAdmin) || userRoles.HasFlag(TenantRole.Yonetici);

            CartSaleRequestDto dto = new CartSaleRequestDto
            {
                CustomerId = request.CustomerId,
                CustomerName = request.CustomerName,
                CustomerPhone = request.CustomerPhone,
                IsYonetici = isYonetici,
                PaymentType = request.PaymentType,
                VatPercent = request.VatPercent,
                CommissionPercent = request.CommissionPercent,
                StaffId = request.StaffId,
                Devices = request.Devices.Select(d => new CartDeviceItemDto
                {
                    DeviceId = d.DeviceId,
                    SalePrice = d.SalePrice
                }).ToList(),
                Accessories = request.Accessories.Select(a => new CartAccessoryItemDto
                {
                    AccessoryId = a.AccessoryId,
                    Quantity = a.Quantity,
                    SalePrice = a.SalePrice,
                    IsGift = a.IsGift
                }).ToList()
            };

            SaleCartResult result = await _saleService.ProcessCartSaleAsync(dto);

            _logger.LogInformation("Sale processed: Devices={DeviceCount} Accessories={AccessoryCount} Success={Success}",
                request.Devices.Count, request.Accessories.Count, result.Success);

            if (result.Errors.Count > 0)
                TempData["Error"] = string.Join(" | ", result.Errors);

            if (result.Successes.Count > 0)
                TempData["Success"] = string.Join(" | ", result.Successes);

            return Json(new { success = result.Success, message = result.Message });
        }

        [HttpGet]
        public async Task<IActionResult> GetSalesHistory(DateTime startDate, DateTime endDate)
        {
            List<SalesHistoryItemDto> items = await _saleService.GetSalesHistoryAsync(startDate, endDate);
            return Json(items.Select(i => new
            {
                i.Id,
                soldDate = i.SoldDate.ToString("dd.MM.yyyy HH:mm"),
                brandModel = $"{i.BrandName} {i.ModelName}".Trim(),
                imei = i.IMEI ?? "-",
                type = i.Type,
                salePrice = i.SalePrice,
                buyerName = i.BuyerName ?? "-",
                isAccessory = i.IsAccessory,
                quantity = i.Quantity,
                saleId = i.SaleId,
                itemCount = i.ItemCount,
                totalQuantity = i.TotalQuantity,
                isCancellationPending = i.IsCancellationPending,
                cancellationReason = i.CancellationReason
            }));
        }

        [HttpGet]
        public async Task<IActionResult> SearchSalesHistory(string q)
        {
            if (string.IsNullOrWhiteSpace(q))
                return Json(new List<object>());

            List<SalesHistoryItemDto> items = await _saleService.SearchSalesHistoryAsync(q.Trim());
            return Json(items.Select(i => new
            {
                i.Id,
                soldDate = i.SoldDate.ToString("dd.MM.yyyy HH:mm"),
                brandModel = $"{i.BrandName} {i.ModelName}".Trim(),
                imei = i.IMEI ?? "-",
                type = i.Type,
                salePrice = i.SalePrice,
                buyerName = i.BuyerName ?? "-",
                isAccessory = i.IsAccessory,
                quantity = i.Quantity,
                saleId = i.SaleId,
                itemCount = i.ItemCount,
                totalQuantity = i.TotalQuantity,
                isCancellationPending = i.IsCancellationPending,
                cancellationReason = i.CancellationReason
            }));
        }

        [HttpGet]
        public async Task<IActionResult> GetCancelledSalesHistory(DateTime startDate, DateTime endDate)
        {
            List<SalesHistoryItemDto> items = await _saleService.GetCancelledSalesHistoryAsync(startDate, endDate);
            return Json(items.Select(i => new
            {
                i.Id,
                soldDate = i.SoldDate.ToString("dd.MM.yyyy HH:mm"),
                brandModel = $"{i.BrandName} {i.ModelName}".Trim(),
                type = i.Type,
                salePrice = i.SalePrice,
                buyerName = i.BuyerName ?? "-",
                saleId = i.SaleId,
                totalQuantity = i.TotalQuantity,
                cancellationReason = i.CancellationReason ?? "-"
            }));
        }

        [HttpGet]
        public IActionResult History()
        {
            ViewData["Title"] = "Satış Geçmişi";
            ViewData["Breadcrumb"] = "Satış Geçmişi";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SaleDetail(int id)
        {
            ViewData["Title"] = "Satış Detayı";
            ViewData["Breadcrumb"] = "Satış / Detay";

            SaleDetailViewModel? model = await _saleService.GetSaleDetailAsync(id);
            if (model == null)
                return NotFound();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelSale(int id, string? cancellationReason)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(cancellationReason) || cancellationReason.Trim().Length < 5)
                {
                    TempData["Error"] = "İptal sebebi en az 5 karakter olmalıdır.";
                    return RedirectToAction(nameof(SaleDetail), new { id });
                }

                string tenantRoleClaim = User.FindFirst(ClaimConstants.TenantRole)?.Value ?? "0";
                int tenantRoleInt = int.TryParse(tenantRoleClaim, out int parsed) ? parsed : 0;
                TenantRole userRoles = (TenantRole)tenantRoleInt;
                bool isYonetici = User.IsInRole(RoleConstants.SuperAdmin) || userRoles.HasFlag(TenantRole.Yonetici);

                if (isYonetici)
                {
                    // Satış iptal edilmeden önce market ilanı olan cihazları bul
                    SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(id);
                    List<int> deviceIdsInSale = saleDetail?.Items
                        .Where(i => i.ItemType == "Device")
                        .Select(i => i.ItemId)
                        .ToList() ?? [];

                    List<int> marketDeviceIds = [];
                    if (deviceIdsInSale.Count > 0)
                    {
                        marketDeviceIds = await _marketService.GetSoldMarketDeviceIdsAsync(deviceIdsInSale);
                    }

                    await _saleService.UndoSaleAsync(id, cancellationReason.Trim());
                    TempData["Success"] = "Satış başarıyla iptal edildi.";

                    if (marketDeviceIds.Count > 0)
                    {
                        TempData["MarketDeviceIds"] = System.Text.Json.JsonSerializer.Serialize(marketDeviceIds);
                    }
                }
                else
                {
                    await _saleService.RequestCancellationAsync(id, cancellationReason.Trim());
                    TempData["Success"] = "İptal talebi yönetici onayına gönderildi.";
                }
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Satış bulunamadı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış iptal hatası. SaleId={SaleId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İptal sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(SaleDetail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> ApproveCancelSale(int id)
        {
            try
            {
                // Onay öncesi market ilanı olan cihazları bul
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(id);
                List<int> deviceIdsInSale = saleDetail?.Items
                    .Where(i => i.ItemType == "Device")
                    .Select(i => i.ItemId)
                    .ToList() ?? [];

                List<int> marketDeviceIds = [];
                if (deviceIdsInSale.Count > 0)
                {
                    marketDeviceIds = await _marketService.GetSoldMarketDeviceIdsAsync(deviceIdsInSale);
                }

                await _saleService.ApproveCancellationAsync(id);
                TempData["Success"] = "İptal talebi onaylandı ve satış iptal edildi.";

                if (marketDeviceIds.Count > 0)
                {
                    TempData["MarketDeviceIds"] = System.Text.Json.JsonSerializer.Serialize(marketDeviceIds);
                }
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Satış bulunamadı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış iptal onayı hatası. SaleId={SaleId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(SaleDetail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> RejectCancelSale(int id)
        {
            try
            {
                await _saleService.RejectCancellationAsync(id);
                TempData["Success"] = "İptal talebi reddedildi.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Satış bulunamadı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış iptal red hatası. SaleId={SaleId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(SaleDetail), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> RevertCancelSale(int id)
        {
            try
            {
                await _saleService.RevertSaleCancellationAsync(id);
                TempData["Success"] = "Satış iptali başarıyla geri çekildi.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Satış bulunamadı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış iptali geri çekme hatası. SaleId={SaleId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(SaleDetail), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            ViewData["Title"] = "Satış Detayı";
            ViewData["Breadcrumb"] = "Satış / Detay";

            DeviceReadDto? device = await _saleService.GetDeviceSaleDetailAsync(id);
            if (device == null || !device.IsSold)
                return NotFound();

            return View(device);
        }

        [HttpGet]
        public async Task<IActionResult> AccessoryDetail(int id)
        {
            ViewData["Title"] = "Aksesuar Satış Detayı";
            ViewData["Breadcrumb"] = "Satış / Aksesuar Detay";

            AccessoryReadDto? accessory = await _accessoryManager.GetByIdAsync(id);
            if (accessory == null || accessory.TotalSoldQuantity <= 0)
                return NotFound();

            return View(accessory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelDeviceSale(int id)
        {
            try
            {
                await _saleService.UndoDeviceSaleAsync(id);
                TempData["Success"] = "Cihaz sat\u0131\u015f\u0131 ba\u015far\u0131yla iptal edildi. Cihaz tekrar stokta.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Cihaz bulunamad\u0131.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cihaz satış iptal hatası. DeviceId={DeviceId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "\u0130ptal s\u0131ras\u0131nda bir hata olu\u015ftu, l\u00fctfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Create));
        }

        [HttpGet]
        public async Task<IActionResult> EditSale(int id)
        {
            ViewData["Title"] = "Sat\u0131\u015f D\u00fczenleme";
            ViewData["Breadcrumb"] = "Sat\u0131\u015f / D\u00fczenleme";

            DeviceReadDto? device = await _saleService.GetDeviceSaleDetailAsync(id);
            if (device == null || !device.IsSold)
                return NotFound();

            return View(device);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSale(int id, decimal salePrice, string? buyerName, string? buyerPhone,
            string? imei, string? condition, string? storage, int? batteryPercentage, string? hasBox, string? hasInvoice)
        {
            try
            {
                if (salePrice < 0)
                {
                    TempData["Error"] = "Sat\u0131\u015f fiyat\u0131 negatif olamaz.";
                    return RedirectToAction(nameof(EditSale), new { id });
                }

                bool? boxVal = hasBox != null ? hasBox == "true" : null;
                bool? invoiceVal = hasInvoice != null ? hasInvoice == "true" : null;

                await _saleService.UpdateDeviceSaleAsync(id, salePrice, buyerName, buyerPhone,
                    imei, condition, storage, batteryPercentage, boxVal, invoiceVal);
                TempData["Success"] = "Sat\u0131\u015f bilgileri ba\u015far\u0131yla g\u00fcncellendi.";
                return RedirectToAction(nameof(Detail), new { id });
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Cihaz bulunamad\u0131.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış düzenleme hatası. DeviceId={DeviceId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "G\u00fcncelleme s\u0131ras\u0131nda bir hata olu\u015ftu, l\u00fctfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(EditSale), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> EditCartSale(int id)
        {
            ViewData["Title"] = "Satış Düzenleme";
            ViewData["Breadcrumb"] = "Satış / Düzenleme";

            try
            {
                SaleEditCartViewModel viewModel = await _saleService.GetEditCartViewModelAsync(id);

                JsonSerializerOptions jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

                ViewBag.DevicesJson = JsonSerializer.Serialize(
                    viewModel.AvailableDevices.Where(d => !d.IsSold).Select(d => new
                    {
                        d.Id,
                        d.BrandId,
                        d.BrandName,
                        d.ModelId,
                        d.ModelName,
                        d.IMEI,
                        d.Condition,
                        d.PurchasePrice,
                        d.AdditionalCost,
                        d.SalePrice,
                        d.IsSecondHand,
                        d.BarcodeNumber
                    }), jsonOptions);

                ViewBag.BrandsJson = JsonSerializer.Serialize(
                    viewModel.Brands.Select(b => new { b.Id, b.Name }), jsonOptions);

                ViewBag.ModelsJson = JsonSerializer.Serialize(
                    viewModel.Models.Select(m => new { m.Id, m.Name }), jsonOptions);

                ViewBag.CategoriesJson = JsonSerializer.Serialize(
                    viewModel.Categories.Select(c => new { c.Id, c.Name }), jsonOptions);

                ViewBag.AccessoriesJson = JsonSerializer.Serialize(
                    viewModel.AvailableAccessories.Where(a => a.StockQuantity > 0).Select(a => new
                    {
                        a.Id,
                        a.CategoryId,
                        a.CategoryName,
                        a.Name,
                        a.StockQuantity,
                        a.PurchasePrice,
                        a.SalePrice,
                        a.BarcodeNumber
                    }), jsonOptions);

                return View(viewModel.Sale);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCartSale(int id, string paymentType, string? vatPercent, string? commissionPercent,
            int[] saleItemIds, int[] quantities, string[] unitPrices,
            int[]? removedSaleItemIds,
            int[]? newDeviceIds, string[]? newDevicePrices,
            int[]? newAccessoryIds, int[]? newAccessoryQuantities, string[]? newAccessoryPrices)
        {
            try
            {
                List<string> errors = [];

                // Validate existing items (only those NOT being removed)
                HashSet<int> removedSet = removedSaleItemIds != null ? new HashSet<int>(removedSaleItemIds) : [];
                if (saleItemIds != null)
                {
                    for (int i = 0; i < saleItemIds.Length; i++)
                    {
                        if (removedSet.Contains(saleItemIds[i])) continue;

                        int qty = quantities != null && quantities.Length > i ? quantities[i] : 0;
                        decimal price = 0;
                        if (unitPrices != null && unitPrices.Length > i && !string.IsNullOrWhiteSpace(unitPrices[i]))
                        {
                            decimal.TryParse(unitPrices[i].Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                        }

                        if (qty <= 0) errors.Add($"Kalem #{i + 1}: Adet 0'dan büyük olmalıdır.");
                        if (price <= 0) errors.Add($"Kalem #{i + 1}: Birim fiyat 0'dan büyük olmalıdır.");
                    }
                }

                // Check that at least one item will remain
                int existingKept = saleItemIds != null ? saleItemIds.Count(sid => !removedSet.Contains(sid)) : 0;
                int newDeviceCount = newDeviceIds?.Length ?? 0;
                int newAccessoryCount = newAccessoryIds?.Length ?? 0;
                if (existingKept + newDeviceCount + newAccessoryCount == 0)
                {
                    TempData["Error"] = "Satışta en az bir kalem bulunmalıdır.";
                    return RedirectToAction(nameof(EditCartSale), new { id });
                }

                if (errors.Count > 0)
                {
                    TempData["Error"] = string.Join(" | ", errors);
                    return RedirectToAction(nameof(EditCartSale), new { id });
                }

                decimal? parsedVat = null;
                if (!string.IsNullOrWhiteSpace(vatPercent))
                {
                    if (decimal.TryParse(vatPercent.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal v))
                        parsedVat = v;
                }

                decimal? parsedCommission = null;
                if (!string.IsNullOrWhiteSpace(commissionPercent))
                {
                    if (decimal.TryParse(commissionPercent.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal c))
                        parsedCommission = c;
                }

                SaleEditDto dto = new SaleEditDto
                {
                    SaleId = id,
                    PaymentType = paymentType ?? "Nakit",
                    VatPercent = parsedVat,
                    CommissionPercent = parsedCommission,
                    Items = [],
                    RemovedSaleItemIds = removedSaleItemIds?.ToList() ?? [],
                    NewDevices = [],
                    NewAccessories = []
                };

                // Existing items (only those not removed)
                if (saleItemIds != null)
                {
                    for (int i = 0; i < saleItemIds.Length; i++)
                    {
                        if (removedSet.Contains(saleItemIds[i])) continue;

                        decimal price = 0;
                        if (unitPrices != null && unitPrices.Length > i && !string.IsNullOrWhiteSpace(unitPrices[i]))
                        {
                            decimal.TryParse(unitPrices[i].Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                        }

                        dto.Items.Add(new SaleEditItemDto
                        {
                            SaleItemId = saleItemIds[i],
                            Quantity = quantities != null && quantities.Length > i ? quantities[i] : 1,
                            UnitPrice = price
                        });
                    }
                }

                // New devices
                if (newDeviceIds != null)
                {
                    for (int i = 0; i < newDeviceIds.Length; i++)
                    {
                        decimal price = 0;
                        if (newDevicePrices != null && newDevicePrices.Length > i && !string.IsNullOrWhiteSpace(newDevicePrices[i]))
                        {
                            decimal.TryParse(newDevicePrices[i].Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                        }
                        if (price <= 0) continue;

                        dto.NewDevices.Add(new SaleEditNewDeviceDto
                        {
                            DeviceId = newDeviceIds[i],
                            SalePrice = price
                        });
                    }
                }

                // New accessories
                if (newAccessoryIds != null)
                {
                    for (int i = 0; i < newAccessoryIds.Length; i++)
                    {
                        decimal price = 0;
                        if (newAccessoryPrices != null && newAccessoryPrices.Length > i && !string.IsNullOrWhiteSpace(newAccessoryPrices[i]))
                        {
                            decimal.TryParse(newAccessoryPrices[i].Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out price);
                        }
                        int qty = newAccessoryQuantities != null && newAccessoryQuantities.Length > i ? newAccessoryQuantities[i] : 1;
                        if (price <= 0 || qty <= 0) continue;

                        dto.NewAccessories.Add(new SaleEditNewAccessoryDto
                        {
                            AccessoryId = newAccessoryIds[i],
                            Quantity = qty,
                            SalePrice = price
                        });
                    }
                }

                await _saleService.UpdateSaleAsync(dto);
                TempData["Success"] = "Satış başarıyla güncellendi.";
                return RedirectToAction(nameof(SaleDetail), new { id });
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Satış bulunamadı.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Satış güncelleme hatası. SaleId={SaleId}", id);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Güncelleme sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(EditCartSale), new { id });
        }

        [HttpGet]
        [IgnoreAntiforgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> GetQuickSaleSlots()
        {
            string tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            if (!int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return Json(new List<object>());

            var slots = await _quickSaleService.GetSlotsAsync(tenantId);
            return Json(slots);
        }

        [HttpGet]
        [IgnoreAntiforgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> GetQuickSaleChips()
        {
            string tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            if (!int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return Json(new List<object>());

            var chips = await _quickSaleService.GetChipsForSalesPageAsync(tenantId);
            return Json(chips.Select(c => new
            {
                c.AccessoryId,
                c.Name,
                c.SalePrice,
                c.StockQuantity,
                c.CategoryId,
                c.CategoryName,
                c.PurchasePrice,
                c.DisplayOrder
            }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> SaveQuickSaleSlots([FromBody] List<SaveQuickSaleSlotRequest> slots)
        {
            string tenantIdClaim = User.FindFirst(ClaimConstants.TenantId)?.Value ?? "0";
            if (!int.TryParse(tenantIdClaim, out int tenantId) || tenantId <= 0)
                return Json(new { success = false, message = "Geçersiz kiracı." });

            if (slots == null || slots.Count == 0)
                return Json(new { success = false, message = "Slot verisi bulunamadı." });

            try
            {
                var dtos = slots.Select(s => new SaveQuickSaleSlotDto
                {
                    DisplayOrder = s.DisplayOrder,
                    AccessoryId = s.AccessoryId
                }).ToList();

                await _quickSaleService.SaveSlotsAsync(tenantId, dtos);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hızlı satış slotları kaydetme hatası");
                return Json(new { success = false, message = "Kaydetme sırasında bir hata oluştu." });
            }
        }
    }

    public class SaveQuickSaleSlotRequest
    {
        public int DisplayOrder { get; set; }
        public int? AccessoryId { get; set; }
    }
}
