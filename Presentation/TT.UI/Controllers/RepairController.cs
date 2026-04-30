using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Application.Authorization;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairModels;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Domain.Exceptions;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Teknisyen, TenantRole.Kasiyer)]
    public class RepairController : Controller
    {
        private const int DefaultPageSize = 20;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

        private static readonly Dictionary<string, byte[]> ImageMagicBytes = new()
        {
            { ".jpg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".jpeg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
            { ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 } }
        };
        private readonly IRepairService _repairService;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<RepairController> _logger;
        private readonly IMapper _mapper;
        private readonly IImageService _imageService;

        private readonly ITenantResolver _tenantResolver;

        public RepairController(
            IRepairService repairService,
            IWebHostEnvironment env,
            ILogger<RepairController> logger,
            IMapper mapper,
            IImageService imageService,
            ITenantResolver tenantResolver)
        {
            _repairService = repairService;
            _env = env;
            _logger = logger;
            _mapper = mapper;
            _imageService = imageService;
            _tenantResolver = tenantResolver;
        }

        public async Task<IActionResult> Index(int page = 1, string? filter = null, string? status = null, string? q = null)
        {
            ViewData["Title"] = "Tamirler";
            ViewData["Breadcrumb"] = "Tamirler";

            if (page < 1) page = 1;

            RepairIndexModel data = await _repairService.GetIndexModelAsync(page, DefaultPageSize, filter, status, q);

            RepairIndexViewModel model = new RepairIndexViewModel
            {
                PendingCount = data.PendingCount,
                BeingRepairedCount = data.BeingRepairedCount,
                RepairedCount = data.RepairedCount,
                DeliveredCount = data.DeliveredCount,
                CancelledCount = data.CancelledCount,
                Repairs = data.Repairs,
                RepairItemsMap = data.RepairItemsMap,
                Page = data.Page,
                PageSize = data.PageSize,
                TotalCount = data.TotalCount,
                TotalPages = data.TotalPages,
                HasPreviousPage = data.HasPreviousPage,
                HasNextPage = data.HasNextPage,
                ActiveStatus = status,
                SearchQuery = q
            };

            return View(model);
        }

        [HttpGet]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Create()
        {
            ViewData["Title"] = "Yeni Tamir Kaydı";
            ViewData["Breadcrumb"] = "Tamirler / Yeni";
            await PopulateDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Create(RepairCreateDto dto, IFormFile? frontPhoto, IFormFile? backPhoto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(dto);
            }

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                dto.FrontPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, frontPhoto, "repairs");
                dto.BackPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, backPhoto, "repairs");

                var created = await _repairService.CreateAsync(dto);
                TempData["Success"] = "Tamir kaydı başarıyla oluşturuldu.";
                TempData["NewRepairId"] = created.Id;
                TempData["NewRepairTrackingNumber"] = created.RepairTrackingNumber;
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
            ViewData["Title"] = "Tamir Düzenle";
            ViewData["Breadcrumb"] = "Tamirler / Düzenle";
            RepairReadDto? repair = await _repairService.GetByIdAsync(id);
            if (repair == null) return NotFound();

            await PopulateDropdowns();
            await PopulatePartDropdowns(id);

            RepairUpdateDto dto = _mapper.Map<RepairUpdateDto>(repair);
            dto.RepairPrice = Math.Round(dto.RepairPrice, 2);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(RepairUpdateDto dto, IFormFile? frontPhoto, IFormFile? backPhoto)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                await PopulatePartDropdowns(dto.Id);
                return View(dto);
            }

            try
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                if (frontPhoto != null)
                    dto.FrontPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, frontPhoto, "repairs");
                if (backPhoto != null)
                    dto.BackPhotoUrl = await _imageService.SaveImageAsWebPAsync(tenantId, backPhoto, "repairs");

                await _repairService.UpdateAsync(dto);
                TempData["Success"] = "Tamir kaydı başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tamir güncellenirken hata oluştu. ID: {Id}", dto.Id);
                string msg = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "Güncelleme sırasında bir hata oluştu, lütfen tekrar deneyin.";
                ModelState.AddModelError("", msg);
                await PopulateDropdowns();
                await PopulatePartDropdowns(dto.Id);
                return View(dto);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            ViewData["Title"] = "Tamir Detayı";
            ViewData["Breadcrumb"] = "Tamirler / Detay";
            RepairReadDto? repair = await _repairService.GetByIdAsync(id);
            if (repair == null) return NotFound();

            RepairPartDropdownModel partData = await _repairService.GetPartDropdownsAsync(id);
            ViewBag.RepairItems = partData.RepairItems;

            return View(repair);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
        public async Task<IActionResult> Delete(int id)
        {
            await _repairService.DeleteAsync(id);
            TempData["Success"] = "Tamir kaydı başarıyla pasife alındı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireTenantRole(TenantRole.Yonetici, TenantRole.Teknisyen, TenantRole.Kasiyer)]
        public async Task<IActionResult> Cancel(int id, string cancellationReason)
        {
            if (string.IsNullOrWhiteSpace(cancellationReason))
            {
                TempData["Error"] = "İptal nedeni boş bırakılamaz.";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                await _repairService.CancelRepairAsync(id, cancellationReason);
                TempData["Success"] = "Tamir kaydı başarıyla iptal edildi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> GetActiveDeadlines()
        {
            IEnumerable<RepairDeadlineDto> activeRepairs = await _repairService.GetActiveDeadlinesAsync();
            return Json(activeRepairs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRepairItem(int repairId, int partId, int quantity, RepairUpdateDto repairDto)
        {
            try
            {
                await _repairService.AddRepairItemAsync(repairId, partId, quantity, repairDto);
                TempData["Success"] = "Parça eklendi.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Parça ekleme hatası. RepairId={RepairId}", repairId);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İşlem sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Edit), new { id = repairId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveRepairItem(int repairItemId, int repairId, RepairUpdateDto repairDto)
        {
            try
            {
                await _repairService.RemoveRepairItemAsync(repairItemId, repairId, repairDto);
                TempData["Success"] = "Parça kaldırıldı.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Parça kaldırma hatası. RepairItemId={RepairItemId}", repairItemId);
                TempData["Error"] = ex is InvalidOperationException or KeyNotFoundException
                    ? ex.Message : "İşlem sırasında bir hata oluştu, lütfen tekrar deneyin.";
            }
            return RedirectToAction(nameof(Edit), new { id = repairId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickPart([FromBody] QuickPartRequest request)
        {
            try
            {
                int partId = await _repairService.CreateQuickPartAsync(
                    request.CategoryId, request.Name, request.StockQuantity,
                    request.PurchasePrice, 0, request.SupplierId);
                return Json(new { success = true, partId });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quick part creation error");
                return Json(new { success = false, message = "İşlem sırasında bir hata oluştu." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickBrand([FromBody] QuickBrandRequest request)
        {
            try
            {
                var result = await _repairService.CreateQuickBrandAsync(request.Name);
                return Json(new { success = true, id = result.Id, name = result.Name });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quick brand creation error");
                return Json(new { success = false, message = "Marka eklenirken bir hata oluştu." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateQuickModel([FromBody] QuickModelRequest request)
        {
            try
            {
                var result = await _repairService.CreateQuickModelAsync(request.BrandId, request.Name);
                return Json(new { success = true, id = result.Id, name = result.Name });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quick model creation error");
                return Json(new { success = false, message = "Model eklenirken bir hata oluştu." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickPurchasePart([FromBody] QuickPurchasePartRequest request)
        {
            try
            {
                int newStock = await _repairService.QuickPurchasePartAsync(
                    request.PartId, request.Quantity, request.PurchasePrice, request.SupplierId);
                return Json(new { success = true, newStock });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Quick purchase part error. PartId={PartId}", request.PartId);
                return Json(new { success = false, message = "İşlem sırasında bir hata oluştu." });
            }
        }

        private async Task PopulateDropdowns()
        {
            RepairDropdownModel dropdowns = await _repairService.GetDropdownsAsync();

            ViewBag.Customers = new SelectList(dropdowns.Customers, "Id", "FullName");
            ViewBag.Brands = new SelectList(dropdowns.Brands, "Id", "Name");
            ViewBag.Models = new SelectList(dropdowns.Models, "Id", "Name");
        }

        private async Task PopulatePartDropdowns(int repairId)
        {
            RepairPartDropdownModel partData = await _repairService.GetPartDropdownsAsync(repairId);

            ViewBag.PartCategories = new SelectList(partData.PartCategories, "Id", "Name");
            ViewBag.RepairItems = partData.RepairItems;
            ViewBag.Suppliers = new SelectList(partData.Suppliers, "Id", "CompanyName");
        }
    }
}
