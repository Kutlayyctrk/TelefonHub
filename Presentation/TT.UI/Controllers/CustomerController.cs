using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Customer;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Enums;
using TT.Domain.Exceptions;
using TT.UI.Models;
using TT.UI.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class CustomerController : Controller
    {
        private const int DefaultPageSize = 20;

        private readonly ICustomerManager _customerManager;
        private readonly IDropdownCacheService _dropdownCache;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(
            ICustomerManager customerManager,
            IDropdownCacheService dropdownCache,
            ITenantResolver tenantResolver,
            ILogger<CustomerController> logger)
        {
            _customerManager = customerManager;
            _dropdownCache = dropdownCache;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Index(int page = 1, string? q = null)
        {
            ViewData["Title"] = "Müşteriler";
            ViewData["Breadcrumb"] = "Müşteriler";

            if (page < 1) page = 1;

            IPagedResult<CustomerReadDto> pagedCustomers = await _customerManager.GetSearchPagedAsync(page, DefaultPageSize, q);

            ViewBag.PagedResult = pagedCustomers;
            ViewBag.SearchQuery = q;
            return View(pagedCustomers.Items);
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici)]
        public IActionResult Create()
        {
            ViewData["Title"] = "Yeni Müşteri";
            ViewData["Breadcrumb"] = "Müşteriler / Yeni";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Create(CustomerCreateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);

            try
            {
                await _customerManager.CreateAsync(dto);
                InvalidateCustomerCaches();
                TempData["Success"] = "Müşteri başarıyla eklendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (SubscriptionLimitException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Müşteri Düzenle";
            ViewData["Breadcrumb"] = "Müşteriler / Düzenle";
            CustomerReadDto? customer = await _customerManager.GetByIdAsync(id);
            if (customer == null) return NotFound();
            CustomerUpdateDto? dto = new CustomerUpdateDto
            {
                Id = customer.Id,
                FullName = customer.FullName,
                PhoneNumber = customer.PhoneNumber,
                Email = customer.Email
            };
            return View(dto);
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Details(int id, [FromServices] ISaleRepository saleRepository, [FromServices] IRepairRepository repairRepository)
        {
            ViewData["Title"] = "Müşteri Detayı";
            ViewData["Breadcrumb"] = "Müşteriler / Detay";

            var customer = await _customerManager.GetByIdAsync(id);
            if (customer == null) return NotFound();

            var sales = await saleRepository.GetAllAsync(s => s.CustomerId == id || (s.CustomerPhone != null && s.CustomerPhone == customer.PhoneNumber));
            var repairs = await repairRepository.GetAllAsync(r => r.CustomerId == id);

            var vm = new CustomerDetailViewModel
            {
                Customer = customer,
                Sales = sales.OrderByDescending(s => s.CreatedDate).ToList(),
                Repairs = repairs.OrderByDescending(r => r.CreatedDate).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Edit(CustomerUpdateDto dto)
        {
            if (!ModelState.IsValid) return View(dto);
            await _customerManager.UpdateAsync(dto);
            InvalidateCustomerCaches();
            TempData["Success"] = "Müşteri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici)]
        public async Task<IActionResult> Delete(int id)
        {
            await _customerManager.DeleteAsync(new CustomerDeleteDto { Id = id });
            InvalidateCustomerCaches();
            TempData["Success"] = "Müşteri başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Search(string q)
        {
            IEnumerable<CustomerReadDto> results = await _customerManager.SearchAsync(q);
            results ??= [];
            return Json(results.Select(c => new { c.Id, c.FullName, c.PhoneNumber }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> CreateQuick([FromBody] CustomerCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                CustomerReadDto result = await _customerManager.GetOrCreateAsync(dto.FullName, dto.PhoneNumber, dto.Email);
                InvalidateCustomerCaches();
                return Json(new { id = result.Id, fullName = result.FullName });
            }
            catch (SubscriptionLimitException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private void InvalidateCustomerCaches()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            _dropdownCache.Invalidate(DropdownCacheKeys.Customers(tenantId));
        }
    }
}
