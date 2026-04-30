using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Public;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class PublicProductService : IPublicProductService
    {
        private readonly AppDbContext _context;

        public PublicProductService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PublicProductDto?> GetProductBySlugAndBarcodeAsync(string tenantSlug, string barcodeNumber)
        {
            if (string.IsNullOrWhiteSpace(tenantSlug) || string.IsNullOrWhiteSpace(barcodeNumber))
                return null;

            // Intentional: public endpoint — resolve tenant by slug without requiring an authenticated tenant context
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(t => t.Slug == tenantSlug && t.Status != DataStatus.Passive)
                .Select(t => new { t.Id, t.CompanyName })
                .FirstOrDefaultAsync();

            if (tenant == null)
                return null;

            // Search Device table
            // Intentional: public endpoint — bypass tenant query filter; manually filtering by resolved tenant.Id
            Device? device = await _context.Devices
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(d => d.Brand)
                .Include(d => d.Model)
                .Where(d => d.TenantId == tenant.Id
                         && d.BarcodeNumber == barcodeNumber
                         && d.Status != DataStatus.Passive)
                .FirstOrDefaultAsync();

            if (device != null)
            {
                string modelName = !string.IsNullOrEmpty(device.CustomModelName)
                    ? device.CustomModelName
                    : (device.Model?.Name ?? "");

                return new PublicProductDto
                {
                    StoreName = tenant.CompanyName,
                    ProductName = $"{device.Brand?.Name} {modelName}".Trim(),
                    BarcodeNumber = barcodeNumber,
                    SalePrice = device.SalePrice,
                    ProductType = device.IsSecondHand ? "2. El Cihaz" : "Sıfır Cihaz",
                    BrandName = device.Brand?.Name,
                    Category = device.Category,
                    Condition = device.Condition,
                    IsSecondHand = device.IsSecondHand,
                    HasInvoice = device.HasInvoice,
                    HasBox = device.HasBox
                };
            }

            // Search Accessory table
            // Intentional: public endpoint — bypass tenant query filter; manually filtering by resolved tenant.Id
            Accessory? accessory = await _context.Accessories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(a => a.Category)
                .Where(a => a.TenantId == tenant.Id
                         && a.BarcodeNumber == barcodeNumber
                         && a.Status != DataStatus.Passive)
                .FirstOrDefaultAsync();

            if (accessory != null)
            {
                return new PublicProductDto
                {
                    StoreName = tenant.CompanyName,
                    ProductName = accessory.Name,
                    BarcodeNumber = barcodeNumber,
                    SalePrice = accessory.SalePrice,
                    ProductType = "Aksesuar",
                    Category = accessory.Category?.Name
                };
            }

            // Search Part table
            // Intentional: public endpoint — bypass tenant query filter; manually filtering by resolved tenant.Id
            Part? part = await _context.Parts
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.TenantId == tenant.Id
                         && p.BarcodeNumber == barcodeNumber
                         && p.Status != DataStatus.Passive)
                .FirstOrDefaultAsync();

            if (part != null)
            {
                return new PublicProductDto
                {
                    StoreName = tenant.CompanyName,
                    ProductName = part.Name,
                    BarcodeNumber = barcodeNumber,
                    SalePrice = part.SalePrice,
                    ProductType = "Yedek Parça",
                    Category = part.Category?.Name
                };
            }

            return null;
        }
    }
}
