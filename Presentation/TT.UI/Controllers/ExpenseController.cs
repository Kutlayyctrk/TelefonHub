using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Expense;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.UI.Helpers;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici)]
    public class ExpenseController : Controller
    {
        private readonly IExpenseManager _expenseManager;
        private readonly ILogger<ExpenseController> _logger;
        private readonly IFeatureAccessService _featureAccessService;
        private readonly ITenantResolver _tenantResolver;
        private readonly IMapper _mapper;

        public ExpenseController(IExpenseManager expenseManager, ILogger<ExpenseController> logger, IFeatureAccessService featureAccessService, ITenantResolver tenantResolver, IMapper mapper)
        {
            _expenseManager = expenseManager;
            _logger = logger;
            _featureAccessService = featureAccessService;
            _tenantResolver = tenantResolver;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasExpenseManagementAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Giderler";
            ViewData["Breadcrumb"] = "Giderler";
            PopulateDropdowns();
            IEnumerable<ExpenseReadDto> expenses = await _expenseManager.GetAllAsync();
            return View(expenses);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasExpenseManagementAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Yeni Gider";
            ViewData["Breadcrumb"] = "Giderler / Yeni";
            PopulateDropdowns();
            ExpenseCreateDto dto = new ExpenseCreateDto
            {
                ExpenseDate = DateTime.Today
            };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExpenseCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View(dto);
            }
            await _expenseManager.CreateAsync(dto);
            TempData["Success"] = "Gider başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            ViewData["Title"] = "Gider Düzenle";
            ViewData["Breadcrumb"] = "Giderler / Düzenle";
            ExpenseReadDto? expense = await _expenseManager.GetByIdAsync(id);
            if (expense == null) return NotFound();
            PopulateDropdowns();
            ExpenseUpdateDto dto = _mapper.Map<ExpenseUpdateDto>(expense);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ExpenseUpdateDto dto)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View(dto);
            }
            await _expenseManager.UpdateAsync(dto);
            TempData["Success"] = "Gider başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _expenseManager.DeleteAsync(new ExpenseDeleteDto { Id = id });
            TempData["Success"] = "Gider başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        private void PopulateDropdowns()
        {
            ViewBag.ExpenseCategories = EnumDisplayExtensions.ToSelectList<ExpenseCategory>();
            ViewBag.ExpensePeriods = EnumDisplayExtensions.ToSelectList<ExpensePeriod>();
        }
    }
}
