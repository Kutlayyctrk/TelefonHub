using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Application.Authorization;
using TT.Application.DTOs.Supplier;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.UI.Helpers;
using TT.UI.Models;
using TT.UI.Services;
using TT.Contract.Repositories;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class SupplierController : Controller
    {
        private readonly ISupplierManager _supplierManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<SupplierController> _logger;

        public SupplierController(
            ISupplierManager supplierManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<SupplierController> logger)
        {
            _supplierManager = supplierManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Tedarikçiler";
            ViewData["Breadcrumb"] = "Tedarikçiler";
            IEnumerable<SupplierReadDto> suppliers = await _supplierManager.GetAllAsync();
            return View(suppliers);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Tedarikçi";
            ViewData["Breadcrumb"] = "Tedarikçiler / Yeni";
            PopulateSupplierTypes();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SupplierCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                PopulateSupplierTypes();
                return View(dto);
            }
            await _supplierManager.CreateAsync(dto);
            InvalidateSupplierCaches();
            TempData["Success"] = "Tedarikçi başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Tedarikçi Düzenle";
            ViewData["Breadcrumb"] = "Tedarikçiler / Düzenle";
            SupplierReadDto? supplier = await _supplierManager.GetByIdAsync(id);
            if (supplier == null) return NotFound();
            PopulateSupplierTypes();
            SupplierUpdateDto dto = new SupplierUpdateDto
            {
                Id = supplier.Id,
                CompanyName = supplier.CompanyName,
                ContactPerson = supplier.ContactPerson,
                Phone = supplier.Phone,
                Email = supplier.Email,
                Address = supplier.Address,
                SupplierType = supplier.SupplierType,
                Notes = supplier.Notes
            };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SupplierUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                PopulateSupplierTypes();
                return View(dto);
            }
            await _supplierManager.UpdateAsync(dto);
            InvalidateSupplierCaches();
            TempData["Success"] = "Tedarikçi başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, [FromServices] IPurchaseRepository purchaseRepository)
        {
            ViewData["Title"] = "Tedarikçi Detayı";
            ViewData["Breadcrumb"] = "Tedarikçiler / Detay";

            var supplier = await _supplierManager.GetByIdAsync(id);
            if (supplier == null) return NotFound();

            var purchases = await purchaseRepository.GetAllAsync(p => p.SupplierId == id);

            var vm = new SupplierDetailViewModel
            {
                Supplier = supplier,
                Purchases = purchases.OrderByDescending(p => p.CreatedDate).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _supplierManager.DeleteAsync(new SupplierDeleteDto { Id = id });
            InvalidateSupplierCaches();
            TempData["Success"] = "Tedarikçi başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        private void InvalidateSupplierCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.Suppliers(tenantId));
        }

        private void PopulateSupplierTypes()
        {
            ViewBag.SupplierTypes = EnumDisplayExtensions.ToSelectList<SupplierType>();
        }
    }
}
