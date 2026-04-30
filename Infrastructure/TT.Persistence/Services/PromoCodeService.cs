using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.PromoCode;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class PromoCodeService : IPromoCodeService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<PromoCodeService> _logger;

        public PromoCodeService(AppDbContext context, ILogger<PromoCodeService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<PromoCodeReadDto>> GetAllAsync()
        {
            return await _context.PromoCodes
                .Where(x => x.Status != DataStatus.Passive)
                .OrderByDescending(x => x.CreatedDate)
                .Select(x => new PromoCodeReadDto
                {
                    Id = x.Id,
                    Code = x.Code,
                    DiscountPercent = x.DiscountPercent,
                    IsActive = x.IsActive,
                    MaxUsageCount = x.MaxUsageCount,
                    CurrentUsageCount = x.CurrentUsageCount,
                    CreatedDate = x.CreatedDate,
                    ExpiresAt = x.ExpiresAt
                })
                .ToListAsync();
        }

        public async Task<PromoCodeReadDto> CreateAsync(PromoCodeCreateDto dto)
        {
            string code = dto.Code.Trim().ToUpperInvariant();

            bool exists = await _context.PromoCodes
                .AnyAsync(x => x.Code == code && x.Status != DataStatus.Passive);

            if (exists)
                throw new InvalidOperationException($"'{code}' kodu zaten mevcut.");

            PromoCode entity = new PromoCode
            {
                Code = code,
                DiscountPercent = dto.DiscountPercent,
                IsActive = true,
                MaxUsageCount = dto.MaxUsageCount,
                CurrentUsageCount = 0,
                ExpiresAt = dto.ExpiresAt.HasValue
                    ? DateTime.SpecifyKind(dto.ExpiresAt.Value, DateTimeKind.Utc)
                    : null,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            _context.PromoCodes.Add(entity);
            await _context.SaveChangesAsync();

            _logger.LogInformation("PromoCode created: {Code} with {Discount}% discount", entity.Code, entity.DiscountPercent);

            return new PromoCodeReadDto
            {
                Id = entity.Id,
                Code = entity.Code,
                DiscountPercent = entity.DiscountPercent,
                IsActive = entity.IsActive,
                MaxUsageCount = entity.MaxUsageCount,
                CurrentUsageCount = entity.CurrentUsageCount,
                CreatedDate = entity.CreatedDate,
                ExpiresAt = entity.ExpiresAt
            };
        }

        public async Task DeleteAsync(int id)
        {
            PromoCode? entity = await _context.PromoCodes.FindAsync(id);
            if (entity == null) return;

            entity.Status = DataStatus.Passive;
            entity.PassiveDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("PromoCode deleted (soft): {Code}", entity.Code);
        }

        public async Task<PromoCodeValidationResultDto> ValidateAsync(string code, decimal originalPrice)
        {
            string normalized = code.Trim().ToUpperInvariant();

            PromoCode? promo = await _context.PromoCodes
                .FirstOrDefaultAsync(x => x.Code == normalized && x.Status != DataStatus.Passive);

            if (promo == null || !promo.IsActive)
            {
                return new PromoCodeValidationResultDto
                {
                    IsValid = false,
                    ErrorMessage = "Geçersiz veya süresi dolmuþ kod."
                };
            }

            if (promo.ExpiresAt.HasValue && promo.ExpiresAt.Value <= DateTime.UtcNow)
            {
                return new PromoCodeValidationResultDto
                {
                    IsValid = false,
                    ErrorMessage = "Geçersiz veya süresi dolmuþ kod."
                };
            }

            if (promo.MaxUsageCount.HasValue && promo.CurrentUsageCount >= promo.MaxUsageCount.Value)
            {
                return new PromoCodeValidationResultDto
                {
                    IsValid = false,
                    ErrorMessage = "Geçersiz veya süresi dolmuþ kod."
                };
            }

            decimal discountAmount = originalPrice * promo.DiscountPercent / 100m;
            decimal discountedPrice = Math.Round(originalPrice - discountAmount, 0);

            return new PromoCodeValidationResultDto
            {
                IsValid = true,
                DiscountPercent = promo.DiscountPercent,
                DiscountedPrice = discountedPrice
            };
        }

        public async Task RecordUsageAsync(string code, int tenantId)
        {
            string normalized = code.Trim().ToUpperInvariant();

            PromoCode? promo = await _context.PromoCodes
                .FirstOrDefaultAsync(x => x.Code == normalized && x.Status != DataStatus.Passive);

            if (promo == null) return;

            promo.CurrentUsageCount++;
            promo.UpdatedDate = DateTime.UtcNow;
            promo.Status = DataStatus.Updated;

            PromoCodeUsage usage = new PromoCodeUsage
            {
                PromoCodeId = promo.Id,
                TenantId = tenantId,
                UsedAt = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            _context.PromoCodeUsages.Add(usage);
            await _context.SaveChangesAsync();

            _logger.LogInformation("PromoCode {Code} used by TenantId={TenantId}", normalized, tenantId);
        }
    }
}
