using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Label;
using TT.Application.Enums;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.UI.Controllers
{
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    [Authorize]
    public class BarcodeController : Controller
    {
        private readonly IBarcodeService _barcodeService;
        private readonly ILabelService _labelService;
        private readonly IDeviceManager _deviceManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IPartManager _partManager;
        private readonly IRepairManager _repairManager;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IAccessoryRepository _accessoryRepository;
        private readonly IPartRepository _partRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantRepository _tenantRepository;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<BarcodeController> _logger;

        public BarcodeController(
            IBarcodeService barcodeService,
            ILabelService labelService,
            IDeviceManager deviceManager,
            IAccessoryManager accessoryManager,
            IPartManager partManager,
            IRepairManager repairManager,
            IDeviceRepository deviceRepository,
            IAccessoryRepository accessoryRepository,
            IPartRepository partRepository,
            IUnitOfWork unitOfWork,
            ITenantRepository tenantRepository,
            ITenantResolver tenantResolver,
            ILogger<BarcodeController> logger)
        {
            _barcodeService = barcodeService;
            _labelService = labelService;
            _deviceManager = deviceManager;
            _accessoryManager = accessoryManager;
            _partManager = partManager;
            _repairManager = repairManager;
            _deviceRepository = deviceRepository;
            _accessoryRepository = accessoryRepository;
            _partRepository = partRepository;
            _unitOfWork = unitOfWork;
            _tenantRepository = tenantRepository;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> GenerateDevice(int id, int quantity, bool isSecondHand, string format = "a4", bool includeBarcode = true)
        {
            Device? device = await _deviceRepository.GetByIdAsync(id);
            if (device == null) return NotFound();

            string? barcodeNumber = device.BarcodeNumber;
            if (string.IsNullOrEmpty(barcodeNumber))
            {
                barcodeNumber = await _barcodeService.GenerateBarcodeNumberAsync();
                device.BarcodeNumber = barcodeNumber;
                _deviceRepository.Update(device);
                await _unitOfWork.CommitAsync();
                _logger.LogInformation("Barcode {Barcode} assigned to Device {DeviceId}", barcodeNumber, id);
            }


            LabelProductType productType = isSecondHand ? LabelProductType.IkinciElCihaz : LabelProductType.SifirCihaz;

            string brandName = device.Brand?.Name ?? "";
            string modelName = !string.IsNullOrEmpty(device.CustomModelName)
                ? device.CustomModelName
                : (device.Model?.Name ?? "");

            string? companyName = await GetCurrentCompanyNameAsync();

            LabelDataDto labelData = new LabelDataDto
            {
                BarcodeNumber = barcodeNumber,
                ProductType = productType,

                IncludeBarcode = includeBarcode,
                SalePrice = device.SalePrice,
                BrandName = brandName,
                ModelName = modelName,
                Category = device.Category,
                Condition = device.Condition,
                HasInvoice = device.HasInvoice,
                HasBox = device.HasBox,
                BatteryPercentage = device.BatteryPercentage,
                WarrantyEndDate = device.WarrantyEndDate,
                CompanyName = companyName
            };

            if (format?.ToLowerInvariant() == "xprinter")
            {
                string commands = _barcodeService.GenerateTSPLCommand(labelData, quantity);
                return Json(new { success = true, commands = commands, type = "tspl", barcodeNumber = barcodeNumber });
            }

            LabelFormat labelFormat = ParseLabelFormat(format);
            byte[] pdfBytes = _labelService.GenerateLabelPdf(labelData, quantity, labelFormat);
            return File(pdfBytes, "application/pdf", $"etiket-{barcodeNumber}.pdf");
        }

        [HttpPost]
        public async Task<IActionResult> GenerateAccessory(int id, int quantity, string format = "a4", bool includeBarcode = true)
        {
            try
            {
                Accessory? accessory = await _accessoryRepository.GetByIdAsync(id);
                if (accessory == null) return NotFound();

                string? barcodeNumber = accessory.BarcodeNumber;
                if (string.IsNullOrEmpty(barcodeNumber))
                {
                    barcodeNumber = await _barcodeService.GenerateBarcodeNumberAsync();
                    accessory.BarcodeNumber = barcodeNumber;
                    _accessoryRepository.Update(accessory);
                    await _unitOfWork.CommitAsync();
                    _logger.LogInformation("Barcode {Barcode} assigned to Accessory {AccessoryId}", barcodeNumber, id);
                }



                string? companyName = await GetCurrentCompanyNameAsync();

                LabelDataDto labelData = new LabelDataDto
                {
                    BarcodeNumber = barcodeNumber,
                    ProductType = LabelProductType.Aksesuar,

                    IncludeBarcode = includeBarcode,
                    SalePrice = accessory.SalePrice,
                    ProductName = accessory.Name,
                    CategoryName = accessory.Category?.Name ?? "",
                    CompanyName = companyName
                };

                if (format?.ToLowerInvariant() == "xprinter")
                {
                    string commands = _barcodeService.GenerateTSPLCommand(labelData, quantity);
                    return Json(new { success = true, commands = commands, type = "tspl", barcodeNumber = barcodeNumber });
                }

                LabelFormat labelFormat = ParseLabelFormat(format);
                byte[] pdfBytes = _labelService.GenerateLabelPdf(labelData, quantity, labelFormat);
                return File(pdfBytes, "application/pdf", $"etiket-{barcodeNumber}.pdf");
            }
            catch (Exception ex)
            {
            _logger.LogError(ex, "Error generating accessory barcode for ID {Id}", id);
                return StatusCode(500, "Barkod oluşturma sırasında bir hata oluştu, lütfen tekrar deneyin.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> GeneratePart(int id, int quantity, string format = "a4", bool includeBarcode = true)
        {
            Part? part = await _partRepository.GetByIdAsync(id);
            if (part == null) return NotFound();

            string? barcodeNumber = part.BarcodeNumber;
            if (string.IsNullOrEmpty(barcodeNumber))
            {
                barcodeNumber = await _barcodeService.GenerateBarcodeNumberAsync();
                part.BarcodeNumber = barcodeNumber;
                _partRepository.Update(part);
                await _unitOfWork.CommitAsync();
                _logger.LogInformation("Barcode {Barcode} assigned to Part {PartId}", barcodeNumber, id);
            }



            string? companyName = await GetCurrentCompanyNameAsync();

            LabelDataDto labelData = new LabelDataDto
            {
                BarcodeNumber = barcodeNumber,
                ProductType = LabelProductType.YedekParca,

                IncludeBarcode = includeBarcode,
                SalePrice = part.SalePrice,
                ProductName = part.Name,
                CategoryName = part.Category?.Name ?? "",
                CompanyName = companyName
            };

            if (format?.ToLowerInvariant() == "xprinter")
            {
                string commands = _barcodeService.GenerateTSPLCommand(labelData, quantity);
                return Json(new { success = true, commands = commands, type = "tspl", barcodeNumber = barcodeNumber });
            }

            LabelFormat labelFormat = ParseLabelFormat(format);
            byte[] pdfBytes = _labelService.GenerateLabelPdf(labelData, quantity, labelFormat);
            return File(pdfBytes, "application/pdf", $"etiket-{barcodeNumber}.pdf");
        }

        [HttpGet]
        public async Task<IActionResult> PreviewDevice(int id)
        {
            Device? device = await _deviceRepository.GetByIdAsync(id);
            if (device == null || string.IsNullOrEmpty(device.BarcodeNumber)) return NotFound();
            return Json(await BuildPreviewAsync(device.BarcodeNumber));
        }

        [HttpGet]
        public async Task<IActionResult> PreviewAccessory(int id)
        {
            try
            {
                Accessory? accessory = await _accessoryRepository.GetByIdAsync(id);
                if (accessory == null || string.IsNullOrEmpty(accessory.BarcodeNumber)) return NotFound();
                return Json(await BuildPreviewAsync(accessory.BarcodeNumber));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error previewing accessory barcode for ID {Id}", id);
                return Json(new { error = true, message = "Barkod önizleme sırasında bir hata oluştu, lütfen tekrar deneyin." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> PreviewPart(int id)
        {
            Part? part = await _partRepository.GetByIdAsync(id);
            if (part == null || string.IsNullOrEmpty(part.BarcodeNumber)) return NotFound();
            return Json(await BuildPreviewAsync(part.BarcodeNumber));
        }

        [HttpPost]
        public async Task<IActionResult> GenerateRepairLabel(int id, int quantity, string format = "a4", bool includeBarcode = true)
        {
            try
            {
                var repair = await _repairManager.GetByIdAsync(id);
                if (repair == null || string.IsNullOrEmpty(repair.RepairTrackingNumber))
                    return NotFound();

                string trackingNumber = repair.RepairTrackingNumber;

                string? companyName = await GetCurrentCompanyNameAsync();

                LabelDataDto labelData = new LabelDataDto
                {
                    BarcodeNumber = trackingNumber,
                    ProductType = LabelProductType.Tamir,

                    IncludeBarcode = includeBarcode,
                    SalePrice = repair.RepairPrice,
                    BrandName = repair.DeviceBrandName ?? "",
                    ModelName = repair.DeviceModelName ?? "",
                    CustomerName = repair.CustomerName,
                    CustomerPhone = repair.CustomerPhone,
                    RepairTrackingNumber = trackingNumber,
                    FaultDescription = repair.FaultDescription,
                    CompanyName = companyName
                };

                if (format?.ToLowerInvariant() == "xprinter")
                {
                    string commands = _barcodeService.GenerateRepairTSPLCommand(labelData, quantity);
                    return Json(new { success = true, commands = commands, type = "tspl", barcodeNumber = trackingNumber });
                }

                LabelFormat labelFormat = ParseLabelFormat(format);
                byte[] pdfBytes = _labelService.GenerateLabelPdf(labelData, quantity, labelFormat);
                return File(pdfBytes, "application/pdf", $"tamir-{trackingNumber}.pdf");
            }
            catch (Exception ex)
            {
            _logger.LogError(ex, "Error generating repair label for ID {Id}", id);
                return StatusCode(500, "Etiket oluşturma sırasında bir hata oluştu, lütfen tekrar deneyin.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> PrintTSPL(string barcodeNumber, string productName, decimal price, int quantity = 1, bool includeBarcode = true, int? batteryPercentage = null, DateTime? warrantyEndDate = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(barcodeNumber))
                    return Json(new { success = false, message = "Barkod numarası zorunludur." });

                if (quantity < 1) quantity = 1;
                if (quantity > 500) quantity = 500;

                string? companyName = await GetCurrentCompanyNameAsync();

                LabelDataDto labelData = new LabelDataDto
                {
                    BarcodeNumber = barcodeNumber,
                    ProductType = LabelProductType.Aksesuar,

                    IncludeBarcode = includeBarcode,
                    SalePrice = price,
                    ProductName = productName ?? "",
                    CompanyName = companyName,
                    BatteryPercentage = batteryPercentage,
                    WarrantyEndDate = warrantyEndDate
                };

                string commands = _barcodeService.GenerateTSPLCommand(labelData, quantity);

                _logger.LogInformation("TSPL commands generated for barcode {Barcode}", barcodeNumber);
                return Json(new { success = true, commands, type = "tspl" });
            }
            catch (Exception ex)
            {
            _logger.LogError(ex, "TSPL command generation error for barcode {Barcode}", barcodeNumber);
                return Json(new { success = false, message = "Komut oluşturma sırasında bir hata oluştu, lütfen tekrar deneyin." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> PrintRepairTSPL(int id, int quantity = 1, bool includeBarcode = true)
        {
            try
            {
                if (quantity < 1) quantity = 1;
                if (quantity > 500) quantity = 500;

                var repair = await _repairManager.GetByIdAsync(id);
                if (repair == null || string.IsNullOrEmpty(repair.RepairTrackingNumber))
                    return Json(new { success = false, message = "Tamir kaydı bulunamadı." });

                string? companyName = await GetCurrentCompanyNameAsync();

                LabelDataDto labelData = new LabelDataDto
                {
                    BarcodeNumber = repair.RepairTrackingNumber,
                    ProductType = LabelProductType.Tamir,

                    IncludeBarcode = includeBarcode,
                    SalePrice = repair.RepairPrice,
                    BrandName = repair.DeviceBrandName ?? "",
                    ModelName = repair.DeviceModelName ?? "",
                    CustomerName = repair.CustomerName,
                    CustomerPhone = repair.CustomerPhone,
                    RepairTrackingNumber = repair.RepairTrackingNumber,
                    FaultDescription = repair.FaultDescription,
                    CompanyName = companyName
                };

                string commands = _barcodeService.GenerateRepairTSPLCommand(labelData, quantity);

                _logger.LogInformation("TSPL repair commands generated for repair {RepairId}", id);
                return Json(new { success = true, commands, type = "tspl" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "TSPL repair command generation error for repair {RepairId}", id);
                return Json(new { success = false, message = "Komut oluşturma sırasında bir hata oluştu, lütfen tekrar deneyin." });
            }
        }

        [HttpGet]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Lookup(string barcodeNumber)
        {
            if (string.IsNullOrWhiteSpace(barcodeNumber))
                return BadRequest(new { message = "Barkod numarası boş." });

            // Barcodes are stored as "XXXXX-XXXXXXX" (5 + dash + 7 digits).
            // Scanned barcodes now encode digits only (Subset C-optimized, no dash),
            // so we accept both forms and reconstruct the dashed variant when the
            // scanned value is 12 digits long without a dash.
            string scanned = barcodeNumber.Trim();
            string digitsOnly = new string(scanned.Where(char.IsDigit).ToArray());
            string? dashedVariant = null;
            if (!scanned.Contains('-') && digitsOnly.Length == 12)
                dashedVariant = digitsOnly[..5] + "-" + digitsOnly[5..];

            // Search Device
            Device? device = await _deviceRepository.FirstOrDefaultAsync(d =>
                d.BarcodeNumber == scanned ||
                (dashedVariant != null && d.BarcodeNumber == dashedVariant));
            if (device != null)
            {
                string brandName = device.Brand?.Name ?? "";
                string modelName = !string.IsNullOrEmpty(device.CustomModelName)
                    ? device.CustomModelName
                    : (device.Model?.Name ?? "");

                return Json(new
                {
                    found = true,
                    productType = "device",
                    id = device.Id,
                    brandName,
                    modelName,
                    imei = device.IMEI,
                    condition = device.Condition,
                    purchasePrice = device.PurchasePrice,
                    salePrice = device.SalePrice,
                    isSecondHand = device.IsSecondHand,
                    isSold = device.IsSold,
                    barcodeNumber = device.BarcodeNumber
                });
            }

            // Search Accessory
            Accessory? accessory = await _accessoryRepository.FirstOrDefaultAsync(a =>
                a.BarcodeNumber == scanned ||
                (dashedVariant != null && a.BarcodeNumber == dashedVariant));
            if (accessory != null)
            {
                return Json(new
                {
                    found = true,
                    productType = "accessory",
                    id = accessory.Id,
                    name = accessory.Name,
                    categoryId = accessory.CategoryId,
                    categoryName = accessory.Category?.Name ?? "",
                    purchasePrice = accessory.PurchasePrice,
                    salePrice = accessory.SalePrice,
                    stockQuantity = accessory.StockQuantity,
                    barcodeNumber = accessory.BarcodeNumber
                });
            }

            // Search Part
            Part? part = await _partRepository.FirstOrDefaultAsync(p =>
                p.BarcodeNumber == scanned ||
                (dashedVariant != null && p.BarcodeNumber == dashedVariant));
            if (part != null)
            {
                return Json(new
                {
                    found = true,
                    productType = "part",
                    id = part.Id,
                    name = part.Name,
                    categoryId = part.CategoryId,
                    categoryName = part.Category?.Name ?? "",
                    purchasePrice = part.PurchasePrice,
                    salePrice = part.SalePrice,
                    stockQuantity = part.StockQuantity,
                    barcodeNumber = part.BarcodeNumber
                });
            }

            return NotFound(new { found = false, message = $"Ürün bulunamadı: {scanned}" });
        }

        private async Task<object> BuildPreviewAsync(string barcodeNumber)
        {
            byte[] code128 = _barcodeService.GenerateCode128Image(barcodeNumber, 600, 150);

            return new
            {
                barcodeNumber,
                code128Base64 = Convert.ToBase64String(code128)
            };
        }

        private async Task<string?> GetCurrentCompanyNameAsync()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId == 0) return null;

            Tenant? tenant = await _tenantRepository.GetByIdAsync(tenantId);
            return tenant?.CompanyName;
        }

        private async Task<string> BuildQrUrlAsync(string barcodeNumber)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            string? slug = await _tenantRepository.GetSlugAsync(tenantId);

            if (string.IsNullOrEmpty(slug))
            {
                try
                {
                    Tenant? tenant = await _tenantRepository.GetByIdAsync(tenantId);
                    if (tenant != null)
                    {
                        // Generate unique slug with tenant ID suffix to avoid UNIQUE constraint violations
                        slug = $"{GenerateSlug(tenant.CompanyName)}-{tenantId}";
                        tenant.Slug = slug;

                        // Only mark Slug as modified instead of full entity update
                        // to avoid unnecessary column updates and potential constraint issues
                        _tenantRepository.Update(tenant);
                        await _unitOfWork.CommitAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Slug olusturulamadi, TenantId={TenantId}. Inner: {Inner}",
                        tenantId, ex.InnerException?.Message ?? ex.Message);
                    slug = null;
                }
            }

            string baseUrl = $"{Request.Scheme}://{Request.Host}";

            if (!string.IsNullOrEmpty(slug))
                return $"{baseUrl}/{slug}/urun/{barcodeNumber}";

            return $"{baseUrl}/urun/{barcodeNumber}";
        }

        private static string GenerateSlug(string text)
        {
            string slug = text.ToLowerInvariant()
                .Replace('ı', 'i').Replace('ğ', 'g').Replace('ü', 'u')
                .Replace('ş', 's').Replace('ö', 'o').Replace('ç', 'c')
                .Replace('İ', 'i').Replace('Ğ', 'g').Replace('Ü', 'u')
                .Replace('Ş', 's').Replace('Ö', 'o').Replace('Ç', 'c');

            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = System.Text.RegularExpressions.Regex.Replace(slug, @"[\s-]+", "-").Trim('-');
            return slug;
        }

        private static LabelFormat ParseLabelFormat(string? format)
        {
            return format?.ToLowerInvariant() switch
            {
                "thermal58" => LabelFormat.Thermal58mm,
                "thermal80" => LabelFormat.Thermal80mm,
                _ => LabelFormat.A4
            };
        }
    }
}
