using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class AccessoryCategoryController : Controller
    {
        private readonly IAccessoryCategoryManager _categoryManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<AccessoryCategoryController> _logger;

        public AccessoryCategoryController(
            IAccessoryCategoryManager categoryManager,
            IAccessoryManager accessoryManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<AccessoryCategoryController> logger)
        {
            _categoryManager = categoryManager;
            _accessoryManager = accessoryManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }
         
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Aksesuar Kategorileri";
            ViewData["Breadcrumb"] = "Aksesuar Kategorileri";
            IEnumerable<AccessoryCategoryReadDto>? categories = await _categoryManager.GetAllAsync();
            IEnumerable<AccessoryReadDto>? accessories = await _accessoryManager.GetAllAsync();
            ViewBag.ItemCounts = accessories.GroupBy(a => a.CategoryId).ToDictionary(g => g.Key, g => g.Count());
            return View(categories);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Aksesuar Kategorisi";
            ViewData["Breadcrumb"] = "Aksesuar Kategorileri / Yeni";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AccessoryCategoryCreateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _categoryManager.CreateAsync(dto);
            InvalidateAccCategoryCaches();
            TempData["Success"] = "Kategori başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Aksesuar Kategorisi Düzenle";
            ViewData["Breadcrumb"] = "Aksesuar Kategorileri / Düzenle";
            AccessoryCategoryReadDto? cat = await _categoryManager.GetByIdAsync(id);
            if (cat == null) return NotFound();
            AccessoryCategoryUpdateDto? dto = new AccessoryCategoryUpdateDto { Id = cat.Id, Name = cat.Name };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AccessoryCategoryUpdateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _categoryManager.UpdateAsync(dto);
            InvalidateAccCategoryCaches();
            TempData["Success"] = "Kategori başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _categoryManager.DeleteAsync(new AccessoryCategoryDeleteDto { Id = id });
            InvalidateAccCategoryCaches();
            TempData["Success"] = "Kategori başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        private void InvalidateAccCategoryCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.AccessoryCategories(tenantId));
        }
    }
}
