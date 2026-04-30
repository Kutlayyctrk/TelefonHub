using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Text.Json;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class AccessoryController : Controller
    {
        private const int DefaultPageSize = 20;

        private readonly IAccessoryManager _accessoryManager;
        private readonly IAccessoryCategoryManager _categoryManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly IPurchaseService _purchaseService;
        private readonly ISaleService _saleService;
        private readonly ILogger<AccessoryController> _logger;

        public AccessoryController(
            IAccessoryManager accessoryManager,
            IAccessoryCategoryManager categoryManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            IPurchaseService purchaseService,
            ISaleService saleService,
            ILogger<AccessoryController> logger)
        {
            _accessoryManager = accessoryManager;
            _categoryManager = categoryManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _purchaseService = purchaseService;
            _saleService = saleService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(int page = 1, string? filter = null, int? categoryId = null, string? search = null, string? stockFilter = null)
        {
            ViewData["Title"] = "Aksesuarlar";
            ViewData["Breadcrumb"] = "Aksesuarlar";

            if (page < 1) page = 1;

            IPagedResult<AccessoryReadDto> pagedAccessories;

            if (!string.IsNullOrEmpty(filter))
            {
                var allAccessories = await _accessoryManager.GetAllAsync();
                var filtered = filter switch
                {
                    "missingbarcode" => allAccessories.Where(a => string.IsNullOrEmpty(a.BarcodeNumber)),
                    "missingprice" => allAccessories.Where(a => a.SalePrice <= 0),
                    _ => allAccessories
                };
                
                pagedAccessories = new PagedResult<AccessoryReadDto>(filtered.ToList(), filtered.Count(), 1, filtered.Count() > 0 ? filtered.Count() : 1);
                ViewBag.IsFiltered = true;
            }
            else
            {
                pagedAccessories = await _accessoryManager.SearchPagedAsync(page, DefaultPageSize, search, categoryId, stockFilter);
            }

            // Summary stats from ALL accessories (not just current page)
            var (totalAccessoryCount, lowStockCount, totalValue) = await _accessoryManager.GetSummaryStatsAsync();
            ViewBag.TotalAccessoryCount = totalAccessoryCount;
            ViewBag.LowStockCount = lowStockCount;
            ViewBag.TotalValue = totalValue;

            // Accurate Monthly Sales Count
            int monthlySalesCount = 0;
            try 
            {
                var now = TTDateTime.Now;
                var startOfMonth = new DateTime(now.Year, now.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1);
                var salesHistory = await _saleService.GetSalesHistoryAsync(startOfMonth, endOfMonth);
                monthlySalesCount = salesHistory.Where(s => s.IsAccessory).Sum(s => s.Quantity);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Aksesuar aylık satış sayısı hesaplanırken hata oluştu.");
            }

            await PopulateCategories();

            ViewBag.PagedResult = pagedAccessories;
            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentStockFilter = stockFilter;
            ViewBag.MonthlySalesCount = monthlySalesCount;
            return View(pagedAccessories.Items);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Aksesuar";
            ViewData["Breadcrumb"] = "Aksesuarlar / Yeni";
            await PopulateCategories();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccessoryCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCategories();
                return View(dto);
            }
            await _accessoryManager.CreateAsync(dto);
            InvalidateAccessoryCaches();
            TempData["Success"] = "Aksesuar ba\u015far\u0131yla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Aksesuar Düzenle";
            ViewData["Breadcrumb"] = "Aksesuarlar / Düzenle";
            AccessoryReadDto? accessory = await _accessoryManager.GetByIdAsync(id);
            if (accessory == null) return NotFound();
            await PopulateCategories();
            AccessoryUpdateDto? dto = new AccessoryUpdateDto
            {
                Id = accessory.Id,
                CategoryId = accessory.CategoryId,
                Name = accessory.Name,
                Description = accessory.Description,
                StockQuantity = accessory.StockQuantity,
                PurchasePrice = accessory.PurchasePrice,
                SalePrice = accessory.SalePrice,
                MinStockLevel = accessory.MinStockLevel
            };
            ViewBag.BarcodeNumber = accessory.BarcodeNumber;
            ViewBag.HasUnpaidDeferredPurchase = await _purchaseService.HasUnpaidDeferredPurchaseForItemAsync("Accessory", id);
            ViewBag.LastPurchasePrice = await _purchaseService.GetLastPurchasePriceForItemAsync("Aksesuar", id);
            ViewBag.TotalSoldQuantity = accessory.TotalSoldQuantity;
            ViewBag.TotalSoldRevenue = accessory.TotalSoldRevenue;
            ViewBag.DefaultSalePrice = accessory.SalePrice;
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AccessoryUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCategories();
                return View(dto);
            }

            await _accessoryManager.UpdateAsync(dto);
            InvalidateAccessoryCaches();
            TempData["Success"] = "Aksesuar ba\u015far\u0131yla g\u00fcncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _accessoryManager.DeleteAsync(new AccessoryDeleteDto { Id = id });
            InvalidateAccessoryCaches();
            TempData["Success"] = "Aksesuar başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Sell()
        {
            ViewData["Title"] = "Aksesuar Satışı";
            ViewData["Breadcrumb"] = "Aksesuarlar / Satış";
            await PopulateSellData();
            return View(new AccessorySellDto { Quantity = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sell(AccessorySellDto dto)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Aksesuar Satışı";
                ViewData["Breadcrumb"] = "Aksesuarlar / Satış";
                await PopulateSellData();
                return View(dto);
            }

            try
            {
                await _accessoryManager.SellAsync(dto);
                _logger.LogInformation("Accessory sold: AccessoryId={AccessoryId} Quantity={Quantity}", dto.AccessoryId, dto.Quantity);
                TempData["Success"] = $"{dto.Quantity} adet aksesuar başarıyla satıldı.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UndoSale(int accessoryId, int quantity, decimal unitSalePrice)
        {
            try
            {
                if (quantity <= 0)
                {
                    TempData["Error"] = "\u0130ptal miktar\u0131 en az 1 olmal\u0131d\u0131r.";
                    return RedirectToAction(nameof(Edit), new { id = accessoryId });
                }

                await _accessoryManager.UndoSaleAsync(accessoryId, quantity, unitSalePrice);
                _logger.LogInformation("Accessory sale undone: AccessoryId={AccessoryId} Quantity={Quantity} UnitPrice={Price}", accessoryId, quantity, unitSalePrice);
                TempData["Success"] = $"{quantity} adet aksesuar sat\u0131\u015f\u0131 iptal edildi. Stok g\u00fcncellendi.";
            }
            catch (KeyNotFoundException)
            {
                TempData["Error"] = "Aksesuar bulunamad\u0131.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Aksesuar satış iptal hatası. AccessoryId={AccessoryId}", accessoryId);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İptal sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Edit), new { id = accessoryId });
        }

        private async Task PopulateCategories()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            IEnumerable<AccessoryCategoryReadDto> categories = await _dropdownCache.GetOrLoadAsync(
                DropdownCacheKeys.AccessoryCategories(tenantId), () => _categoryManager.GetAllAsync());
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
        }

        private async Task PopulateSellData()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            IEnumerable<AccessoryCategoryReadDto> categories = await _dropdownCache.GetOrLoadAsync(
                DropdownCacheKeys.AccessoryCategories(tenantId), () => _categoryManager.GetAllAsync());
            IEnumerable<AccessoryReadDto>? accessories = await _accessoryManager.GetAllAsync();

            JsonSerializerOptions? jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            ViewBag.CategoriesJson = JsonSerializer.Serialize(
                categories.Select(c => new { c.Id, c.Name }), jsonOptions);
            ViewBag.AccessoriesJson = JsonSerializer.Serialize(
                accessories.Select(a => new { a.Id, a.CategoryId, a.Name, a.StockQuantity, a.SalePrice }), jsonOptions);
        }

        private void InvalidateAccessoryCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.AccessoryCategories(tenantId));
        }
    }
}
