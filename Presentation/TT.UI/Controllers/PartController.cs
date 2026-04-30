using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Application.Authorization;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Enums;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer, TenantRole.Teknisyen)]
    public class PartController : Controller
    {
        private const int DefaultPageSize = 20;

        private readonly IPartManager _partManager;
        private readonly IPartCategoryManager _partCategoryManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly IPurchaseService _purchaseService;
        private readonly ILogger<PartController> _logger;

        private readonly IRepairItemManager _repairItemManager;

        public PartController(
            IPartManager partManager,
            IPartCategoryManager partCategoryManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            IPurchaseService purchaseService,
            ILogger<PartController> logger,
            IRepairItemManager repairItemManager)
        {
            _partManager = partManager;
            _partCategoryManager = partCategoryManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _purchaseService = purchaseService;
            _logger = logger;
            _repairItemManager = repairItemManager;
        }

        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Index(int page = 1, string? filter = null, int? categoryId = null)
        {
            ViewData["Title"] = "Parçalar";
            ViewData["Breadcrumb"] = "Parçalar";

            if (page < 1) page = 1;

            IPagedResult<PartReadDto> pagedParts = await _partManager.GetPagedAsync(page, DefaultPageSize);

            if (!string.IsNullOrEmpty(filter))
            {
                var allParts = await _partManager.GetAllAsync();
                var filtered = filter switch
                {
                    "missingbarcode" => allParts.Where(p => string.IsNullOrEmpty(p.BarcodeNumber)),
                    "missingprice" => allParts.Where(p => p.SalePrice <= 0),
                    _ => allParts
                };

                // For simplicity and since these are small exception lists, we'll bypass paging for filters
                pagedParts = new PagedResult<PartReadDto>(filtered.ToList(), filtered.Count(), 1, filtered.Count() > 0 ? filtered.Count() : 1);
                ViewBag.IsFiltered = true;
            }

            // Bu ay kullanılan yedek parça adedi
            int usedPartsThisMonth = 0;
            try
            {
                usedPartsThisMonth = await _repairItemManager.GetCurrentMonthUsedPartCountAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Bu ay kullanılan yedek parça adedi alınırken hata oluştu.");
            }
            ViewBag.UsedPartsThisMonth = usedPartsThisMonth;

            await PopulateCategories();

            ViewBag.PagedResult = pagedParts;
            ViewBag.SelectedCategoryId = categoryId;
            return View(pagedParts.Items);
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Parça";
            ViewData["Breadcrumb"] = "Parçalar / Yeni";
            await PopulateCategories();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Create(PartCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCategories();
                return View(dto);
            }
            await _partManager.CreateAsync(dto);
            InvalidatePartCaches();
            TempData["Success"] = "Parça başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Parça Düzenle";
            ViewData["Breadcrumb"] = "Parçalar / Düzenle";
            PartReadDto? part = await _partManager.GetByIdAsync(id);
            if (part == null) return NotFound();
            await PopulateCategories();
            PartUpdateDto? dto = new PartUpdateDto
            {
                Id = part.Id,
                CategoryId = part.CategoryId,
                Name = part.Name,
                StockQuantity = part.StockQuantity,
                PurchasePrice = part.PurchasePrice,
                MinStockLevel = part.MinStockLevel
            };
            ViewBag.BarcodeNumber = part.BarcodeNumber;
            ViewBag.SalePrice = part.SalePrice;
            ViewBag.HasUnpaidDeferredPurchase = await _purchaseService.HasUnpaidDeferredPurchaseForItemAsync("Part", id);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Edit(PartUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCategories();
                return View(dto);
            }

            // Preserve weighted average cost from database
            PartReadDto? existing = await _partManager.GetByIdAsync(dto.Id);
            if (existing == null) return NotFound();
            dto.PurchasePrice = existing.PurchasePrice;

            await _partManager.UpdateAsync(dto);
            InvalidatePartCaches();
            TempData["Success"] = "Parça başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Delete(int id)
        {
            await _partManager.DeleteAsync(new PartDeleteDto { Id = id });
            InvalidatePartCaches();
            TempData["Success"] = "Parça başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer, TenantRole.Teknisyen)]
        public async Task<IActionResult> GetByCategory(int categoryId)
        {
            IEnumerable<PartReadDto>? allParts = await _partManager.GetAllAsync();
            IEnumerable<object> filtered = allParts.Where(p => p.CategoryId == categoryId)
                                   .Select(p => new { p.Id, p.Name, p.StockQuantity, p.PurchasePrice });
            return Json(filtered);
        }

        private async Task PopulateCategories()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            IEnumerable<PartCategoryReadDto> categories = await _dropdownCache.GetOrLoadAsync(
                DropdownCacheKeys.PartCategories(tenantId), () => _partCategoryManager.GetAllAsync());
            ViewBag.Categories = new SelectList(categories, "Id", "Name");
        }

        private void InvalidatePartCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.PartCategories(tenantId));
        }
    }
}
