using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Market;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class MarketService : IMarketService
    {
        private readonly AppDbContext _context;
        private readonly IMarketListingRepository _marketRepo;
        private readonly IDeviceRepository _deviceRepo;
        private readonly ITenantRepository _tenantRepo;
        private readonly ITenantResolver _tenantResolver;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IAutoNotificationService _autoNotification;

        public MarketService(
            AppDbContext context,
            IMarketListingRepository marketRepo,
            IDeviceRepository deviceRepo,
            ITenantRepository tenantRepo,
            ITenantResolver tenantResolver,
            IUnitOfWork unitOfWork,
            IAutoNotificationService autoNotification)
        {
            _context = context;
            _marketRepo = marketRepo;
            _deviceRepo = deviceRepo;
            _tenantRepo = tenantRepo;
            _tenantResolver = tenantResolver;
            _unitOfWork = unitOfWork;
            _autoNotification = autoNotification;
        }

        // ?? Market'e Ýlan Ekleme ????????????????????????????????

        public async Task<int> AddToMarketAsync(MarketListingCreateDto dto, int userId)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId == 0)
                throw new InvalidOperationException("Geçerli bir iþletme bulunamadý.");

            Tenant? tenant = await _tenantRepo.GetByIdAsync(tenantId);
            if (tenant == null)
                throw new InvalidOperationException("Ýþletme bulunamadý.");

            if (string.IsNullOrWhiteSpace(tenant.City))
                throw new InvalidOperationException("Markete ürün eklemek için önce þehir bilginizi kaydetmelisiniz.");

            Device? device = await _deviceRepo.GetByIdAsync(dto.DeviceId);
            if (device == null)
                throw new InvalidOperationException("Cihaz bulunamadý.");

            if (device.IsSold)
                throw new InvalidOperationException("Satýlmýþ bir cihaz markete eklenemez.");

            // Ayný cihaz zaten markette mi?
            bool alreadyListed = await _marketRepo.AnyAsync(x => x.DeviceId == dto.DeviceId && x.IsActive);
            if (alreadyListed)
                throw new InvalidOperationException("Bu cihaz zaten markette.");

            string brandName = device.Brand?.Name ?? device.CustomModelName ?? "Bilinmiyor";
            string modelName = device.Model?.Name ?? device.CustomModelName ?? "Bilinmiyor";

            var listing = new MarketListing
            {
                TenantId = tenantId,
                DeviceId = dto.DeviceId,
                DealerPrice = dto.DealerPrice,
                City = tenant.City,
                District = tenant.District,
                ContactName = tenant.CompanyName,
                ContactPhone = tenant.Phone,
                ContactEmail = tenant.Email,
                Description = dto.Description,
                IsActive = true,
                BrandName = brandName,
                ModelName = modelName,
                Storage = device.Storage,
                Color = device.Color,
                BatteryPercentage = device.BatteryPercentage,
                Condition = device.Condition,
                Category = device.Category,
                IsSecondHand = device.IsSecondHand,
                Photo1Url = device.DevicePhoto1Url,
                Photo2Url = device.DevicePhoto2Url,
                Origin = device.Origin,
                HasWarranty = device.HasWarranty,
                WarrantyEndDate = device.WarrantyEndDate,
                CreatedByUserId = userId
            };

            await _marketRepo.AddAsync(listing);
            await _unitOfWork.CommitAsync();

            return listing.Id;
        }

        public async Task RemoveFromMarketAsync(int listingId)
        {
            MarketListing? listing = await _marketRepo.GetByIdAsync(listingId);
            if (listing == null)
                throw new InvalidOperationException("Ýlan bulunamadý.");

            listing.IsActive = false;
            listing.UpdatedDate = TTDateTime.Now;
            _marketRepo.Update(listing);
            await _unitOfWork.CommitAsync();
        }

        public async Task<List<MyMarketListingDto>> GetMyListingsAsync()
        {
            IEnumerable<MarketListing> listings = await _marketRepo.GetAllAsync();
            return listings
                .OrderByDescending(x => x.CreatedDate)
                .Select(x => new MyMarketListingDto
                {
                    Id = x.Id,
                    DeviceId = x.DeviceId,
                    DealerPrice = x.DealerPrice,
                    BrandName = x.BrandName,
                    ModelName = x.ModelName,
                    Storage = x.Storage,
                    Color = x.Color,
                    Condition = x.Condition,
                    IsActive = x.IsActive,
                    IsSold = x.IsSold,
                    CreatedDate = x.CreatedDate,
                    ViewCount = x.ViewCount
                })
                .ToList();
        }

        public async Task<bool> IsDeviceOnMarketAsync(int deviceId)
        {
            return await _marketRepo.AnyAsync(x => x.DeviceId == deviceId && x.IsActive);
        }

        public async Task<Dictionary<int, int>> GetActiveListingMapAsync()
        {
            IEnumerable<MarketListing> listings = await _marketRepo.GetAllAsync(x => x.IsActive);
            return listings.ToDictionary(x => x.DeviceId, x => x.Id);
        }

        // ?? Market Arama (Cross-Tenant) ????????????????????????

        public async Task<MarketSearchResultDto> SearchAsync(MarketSearchFilterDto filter)
        {
            IQueryable<MarketListing> query = _marketRepo.GetAllActiveListingsQuery();

            // Þehir filtresi
            if (!string.IsNullOrWhiteSpace(filter.City))
                query = query.Where(x => x.City == filter.City);

            // Ýlçe filtresi
            if (!string.IsNullOrWhiteSpace(filter.District))
                query = query.Where(x => x.District == filter.District);

            // Marka filtresi
            if (!string.IsNullOrWhiteSpace(filter.BrandName))
                query = query.Where(x => x.BrandName == filter.BrandName);

            // Model filtresi
            if (!string.IsNullOrWhiteSpace(filter.ModelName))
                query = query.Where(x => x.ModelName == filter.ModelName);

            // Storage filtresi
            if (!string.IsNullOrWhiteSpace(filter.Storage))
                query = query.Where(x => x.Storage == filter.Storage);

            // Renk filtresi
            if (!string.IsNullOrWhiteSpace(filter.Color))
                query = query.Where(x => x.Color == filter.Color);

            // Kategori filtresi
            if (!string.IsNullOrWhiteSpace(filter.Category))
                query = query.Where(x => x.Category == filter.Category);

            // Durum filtresi
            if (!string.IsNullOrWhiteSpace(filter.Condition))
                query = query.Where(x => x.Condition == filter.Condition);

            // Pil yüzdesi filtresi
            if (filter.MinBatteryPercentage.HasValue)
                query = query.Where(x => x.BatteryPercentage >= filter.MinBatteryPercentage.Value);

            // Fiyat aralýðý
            if (filter.MinPrice.HasValue)
                query = query.Where(x => x.DealerPrice >= filter.MinPrice.Value);
            if (filter.MaxPrice.HasValue)
                query = query.Where(x => x.DealerPrice <= filter.MaxPrice.Value);

            // 2. El / Sýfýr filtresi
            if (filter.IsSecondHand.HasValue)
                query = query.Where(x => x.IsSecondHand == filter.IsSecondHand.Value);

            // Serbest metin arama
            if (!string.IsNullOrWhiteSpace(filter.SearchText))
            {
                string search = filter.SearchText.ToLower();
                query = query.Where(x =>
                    x.BrandName.ToLower().Contains(search) ||
                    x.ModelName.ToLower().Contains(search) ||
                    (x.Description != null && x.Description.ToLower().Contains(search)));
            }

            int totalCount = await query.CountAsync();

            List<MarketListing> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return new MarketSearchResultDto
            {
                TotalCount = totalCount,
                Page = filter.Page,
                PageSize = filter.PageSize,
                Items = items.Select(x => new MarketListingReadDto
                {
                    Id = x.Id,
                    TenantId = x.TenantId,
                    CompanyName = x.Tenant?.CompanyName ?? x.ContactName,
                    DealerPrice = x.DealerPrice,
                    City = x.City,
                    District = x.District,
                    BrandName = x.BrandName,
                    ModelName = x.ModelName,
                    Storage = x.Storage,
                    Color = x.Color,
                    BatteryPercentage = x.BatteryPercentage,
                    Condition = x.Condition,
                    Category = x.Category,
                    IsSecondHand = x.IsSecondHand,
                    Photo1Url = x.Photo1Url,
                    Photo2Url = x.Photo2Url,
                    Origin = x.Origin,
                    HasWarranty = x.HasWarranty,
                    WarrantyEndDate = x.WarrantyEndDate,
                    Description = x.Description,
                    CreatedDate = x.CreatedDate,
                    IsSold = x.IsSold,
                    SoldAt = x.SoldAt,
                    ViewCount = x.ViewCount
                }).ToList()
            };
        }

        public async Task<MarketListingDetailDto?> GetListingDetailAsync(int listingId)
        {
            MarketListing? listing = await _marketRepo.GetListingDetailAsync(listingId);
            if (listing == null) return null;

            return new MarketListingDetailDto
            {
                Id = listing.Id,
                TenantId = listing.TenantId,
                CompanyName = listing.Tenant?.CompanyName ?? listing.ContactName,
                DealerPrice = listing.DealerPrice,
                City = listing.City,
                District = listing.District,
                BrandName = listing.BrandName,
                ModelName = listing.ModelName,
                Storage = listing.Storage,
                Color = listing.Color,
                BatteryPercentage = listing.BatteryPercentage,
                Condition = listing.Condition,
                Category = listing.Category,
                IsSecondHand = listing.IsSecondHand,
                Photo1Url = listing.Photo1Url,
                Photo2Url = listing.Photo2Url,
                Origin = listing.Origin,
                HasWarranty = listing.HasWarranty,
                WarrantyEndDate = listing.WarrantyEndDate,
                Description = listing.Description,
                CreatedDate = listing.CreatedDate,
                ContactName = listing.ContactName,
                ContactPhone = listing.ContactPhone,
                ContactEmail = listing.ContactEmail,
                IsSold = listing.IsSold,
                SoldAt = listing.SoldAt,
                ViewCount = listing.ViewCount
            };
        }

        // Görüntülenme sayacý

        public async Task IncrementViewCountAsync(int listingId, int currentTenantId)
        {
            // Kendi ilanýný görüntüleyen tenant sayýlmaz
            var listing = await _context.Set<MarketListing>()
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == listingId && x.IsActive && x.Status != DataStatus.Passive);

            if (listing == null) return;
            if (listing.TenantId == currentTenantId) return;

            // Raw SQL ile güncelleme — cross-tenant IDOR korumasýný bypass eder
            // Sadece ViewCount artýrýldýðý için güvenlidir
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE MarketListings SET ViewCount = ViewCount + 1 WHERE Id = {listingId}");

            // Auto-notification: 10'un katlarýnda görüntülenme bildirimi
            int newViewCount = listing.ViewCount + 1;
            if (newViewCount > 0 && newViewCount % 10 == 0)
            {
                string deviceName = $"{listing.BrandName} {listing.ModelName}".Trim();
                await _autoNotification.SendToRoleAsync(listing.TenantId, TenantRole.Yonetici,
                    "\u0130lan G\u00f6r\u00fcnt\u00fclenme",
                    $"\"{deviceName}\" ilan\u0131n\u0131z {newViewCount} kez g\u00f6r\u00fcnt\u00fclendi!",
                    NotificationType.Info,
                    "/Market/MyListings");
            }
        }

        // Satýþ Entegrasyonu

        public async Task MarkListingAsSoldByDeviceIdAsync(int deviceId)
        {
            MarketListing? listing = await _marketRepo.GetActiveListingByDeviceIdAsync(deviceId);
            if (listing == null) return;

            listing.IsSold = true;
            listing.SoldAt = TTDateTime.Now;
            listing.UpdatedDate = TTDateTime.Now;
            _marketRepo.Update(listing);
            await _unitOfWork.CommitAsync();
        }

        public async Task ReactivateListingByDeviceIdAsync(int deviceId)
        {
            var listing = await _context.Set<MarketListing>()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.DeviceId == deviceId && x.IsActive && x.IsSold && x.Status != DataStatus.Passive);
            if (listing == null) return;

            listing.IsSold = false;
            listing.SoldAt = null;
            listing.UpdatedDate = TTDateTime.Now;
            _marketRepo.Update(listing);
            await _unitOfWork.CommitAsync();
        }

        public async Task CleanupSoldListingsAsync()
        {
            DateTime cutoff = TTDateTime.Now.AddHours(-24);
            var expiredListings = await _context.Set<MarketListing>()
                .IgnoreQueryFilters()
                .Where(x => x.IsActive && x.IsSold && x.SoldAt.HasValue && x.SoldAt.Value <= cutoff && x.Status != DataStatus.Passive)
                .ToListAsync();

            foreach (var listing in expiredListings)
            {
                listing.IsActive = false;
                listing.UpdatedDate = TTDateTime.Now;
            }

            if (expiredListings.Count > 0)
            {
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<int>> GetSoldMarketDeviceIdsAsync(IEnumerable<int> deviceIds)
        {
            var ids = deviceIds.ToList();
            if (ids.Count == 0) return [];

            return await _context.Set<MarketListing>()
                .IgnoreQueryFilters()
                .Where(x => ids.Contains(x.DeviceId) && x.IsActive && x.IsSold && x.Status != DataStatus.Passive)
                .Select(x => x.DeviceId)
                .ToListAsync();
        }

        // Filtre Yardýmcýlarý (Cross-Tenant)

        public async Task<List<string>> GetAvailableCitiesAsync()
        {
            return await _marketRepo.GetAllActiveListingsQuery()
                .Select(x => x.City)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<string>> GetDistrictsAsync(string city)
        {
            return await _marketRepo.GetAllActiveListingsQuery()
                .Where(x => x.City == city && x.District != null)
                .Select(x => x.District!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<string>> GetAvailableBrandsAsync()
        {
            return await _marketRepo.GetAllActiveListingsQuery()
                .Select(x => x.BrandName)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<string>> GetAvailableModelsAsync(string? brandName)
        {
            IQueryable<MarketListing> query = _marketRepo.GetAllActiveListingsQuery();
            if (!string.IsNullOrWhiteSpace(brandName))
                query = query.Where(x => x.BrandName == brandName);

            return await query
                .Select(x => x.ModelName)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<string>> GetAvailableStoragesAsync()
        {
            return await _marketRepo.GetAllActiveListingsQuery()
                .Where(x => x.Storage != null)
                .Select(x => x.Storage!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        public async Task<List<string>> GetAvailableColorsAsync()
        {
            return await _marketRepo.GetAllActiveListingsQuery()
                .Where(x => x.Color != null)
                .Select(x => x.Color!)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
        }

        // ?? Tenant Konum Yönetimi ??????????????????????????????

        public async Task<bool> HasTenantLocationAsync()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId == 0) return false;

            Tenant? tenant = await _tenantRepo.GetByIdAsync(tenantId);
            return tenant != null && !string.IsNullOrWhiteSpace(tenant.City);
        }

        public async Task UpdateTenantLocationAsync(TenantLocationUpdateDto dto)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId == 0)
                throw new InvalidOperationException("Geçerli bir iþletme bulunamadý.");

            Tenant? tenant = await _tenantRepo.GetByIdAsync(tenantId);
            if (tenant == null)
                throw new InvalidOperationException("Ýþletme bulunamadý.");

            tenant.City = dto.City.Trim();
            tenant.District = dto.District?.Trim();
            tenant.UpdatedDate = TTDateTime.Now;
            _tenantRepo.Update(tenant);
            await _unitOfWork.CommitAsync();
        }

        public async Task<TenantLocationUpdateDto?> GetTenantLocationAsync()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (tenantId == 0) return null;

            Tenant? tenant = await _tenantRepo.GetByIdAsync(tenantId);
            if (tenant == null) return null;

            return new TenantLocationUpdateDto
            {
                City = tenant.City ?? "",
                District = tenant.District
            };
        }
    }
}
