using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class PartCategoryController : Controller
    {
        private readonly IPartCategoryManager _partCategoryManager;
        private readonly IPartManager _partManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<PartCategoryController> _logger;

        public PartCategoryController(
            IPartCategoryManager partCategoryManager,
            IPartManager partManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<PartCategoryController> logger)
        {
            _partCategoryManager = partCategoryManager;
            _partManager = partManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Parça Kategorileri";
            ViewData["Breadcrumb"] = "Kategoriler";
           IEnumerable<PartCategoryReadDto>? categories = await _partCategoryManager.GetAllAsync();
            IEnumerable<PartReadDto>? parts = await _partManager.GetAllAsync();
            ViewBag.PartCounts = parts.GroupBy(p => p.CategoryId).ToDictionary(g => g.Key, g => g.Count());
            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Kategori";
            ViewData["Breadcrumb"] = "Kategoriler / Yeni";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PartCategoryCreateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _partCategoryManager.CreateAsync(dto);
            InvalidatePartCategoryCaches();
            TempData["Success"] = "Kategori başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Kategori Düzenle";
            ViewData["Breadcrumb"] = "Kategoriler / Düzenle";
            PartCategoryReadDto cat = await _partCategoryManager.GetByIdAsync(id);
            if (cat == null) return NotFound();
            PartCategoryUpdateDto? dto = new PartCategoryUpdateDto { Id = cat.Id, Name = cat.Name };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PartCategoryUpdateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _partCategoryManager.UpdateAsync(dto);
            InvalidatePartCategoryCaches();
            TempData["Success"] = "Kategori başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _partCategoryManager.DeleteAsync(new PartCategoryDeleteDto { Id = id });
            InvalidatePartCategoryCaches();
            TempData["Success"] = "Kategori başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        private void InvalidatePartCategoryCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.PartCategories(tenantId));
        }
    }
}
