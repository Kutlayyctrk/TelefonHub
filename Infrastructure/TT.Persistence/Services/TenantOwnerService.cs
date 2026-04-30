using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class TenantOwnerService : ITenantOwnerService
    {
        private readonly AppDbContext _context;
        private readonly IFeatureAccessService _featureAccess;
        private readonly ISubscriptionService _subscriptionService;
        private readonly IDistributedCache _cache;

        public TenantOwnerService(
            AppDbContext context,
            IFeatureAccessService featureAccess,
            ISubscriptionService subscriptionService,
            IDistributedCache cache)
        {
            _context = context;
            _featureAccess = featureAccess;
            _subscriptionService = subscriptionService;
            _cache = cache;
        }

        public async Task<List<TenantOwnerListDto>> GetAllAsync()
        {
            return await _context.TenantOwners
                .IgnoreQueryFilters()
                .OrderByDescending(o => o.CreatedDate)
                .Select(o => new TenantOwnerListDto
                {
                    Id = o.Id,
                    FullName = o.FullName,
                    Email = o.Email,
                    BranchCount = o.Tenants.Count(t => t.Status != DataStatus.Passive),
                    Status = o.Status,
                    CreatedDate = o.CreatedDate
                })
                .ToListAsync();
        }

        public async Task<TenantOwnerDetailDto?> GetDetailAsync(int id)
        {
            var owner = await _context.TenantOwners
                .IgnoreQueryFilters()
                .Include(o => o.Tenants.Where(t => t.Status != DataStatus.Passive))
                .FirstOrDefaultAsync(o => o.Id == id);

            if (owner == null) return null;

            return new TenantOwnerDetailDto
            {
                Id = owner.Id,
                UserId = owner.UserId,
                FullName = owner.FullName,
                Email = owner.Email,
                Status = owner.Status,
                CreatedDate = owner.CreatedDate,
                AssignedTenants = owner.Tenants.Select(t => new TenantOwnerBranchDto
                {
                    TenantId = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    Phone = t.Phone
                }).ToList()
            };
        }

        public async Task<int> CreateAsync(int userId, string fullName, string email, DateTime subscriptionStartDate, DateTime subscriptionEndDate)
        {
            var owner = new TenantOwner
            {
                UserId = userId,
                FullName = fullName,
                Email = email,
                Plan = SubscriptionPlan.Zincir,
                SubscriptionStartDate = subscriptionStartDate,
                SubscriptionEndDate = subscriptionEndDate,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.TenantOwners.Add(owner);
            await _context.SaveChangesAsync();

            // Set the user's TenantOwnerId
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user != null)
            {
                user.TenantOwnerId = owner.Id;
                await _context.SaveChangesAsync();
            }

            return owner.Id;
        }

        public async Task UpdateAsync(int id, string fullName, string email)
        {
            var owner = await _context.TenantOwners
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (owner == null) return;

            owner.FullName = fullName;
            owner.Email = email;
            owner.UpdatedDate = TTDateTime.Now;
            owner.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();
        }

        public async Task DeactivateAsync(int id)
        {
            var owner = await _context.TenantOwners
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (owner == null) return;

            owner.Status = DataStatus.Passive;
            owner.PassiveDate = TTDateTime.Now;

            await _context.SaveChangesAsync();
        }

        public async Task ActivateAsync(int id)
        {
            var owner = await _context.TenantOwners
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (owner == null) return;

            owner.Status = DataStatus.Updated;
            owner.UpdatedDate = TTDateTime.Now;
            owner.PassiveDate = null;

            await _context.SaveChangesAsync();
        }

        public async Task<List<TenantOwnerAssignableTenantDto>> GetUnassignedTenantsAsync()
        {
            return await _context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.Status != DataStatus.Passive && t.TenantOwnerId == null)
                .OrderBy(t => t.CompanyName)
                .Select(t => new TenantOwnerAssignableTenantDto
                {
                    TenantId = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email
                })
                .ToListAsync();
        }

        public async Task AssignTenantAsync(int tenantOwnerId, int tenantId)
        {
            var owner = await _context.TenantOwners.FirstOrDefaultAsync(o => o.Id == tenantOwnerId);
            if (owner == null) return;

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId && t.Status != DataStatus.Passive);

            if (tenant == null) return;

            // Yedekleme işlemi: Eğer şubenin mevcut paketi 'Trial' değilse ve bitmemişse yedekle
            if (tenant.Plan != SubscriptionPlan.Trial && tenant.SubscriptionEndDate > DateTime.UtcNow)
            {
                tenant.PreviousPlan = tenant.Plan;
                tenant.PreviousSubscriptionStartDate = tenant.SubscriptionStartDate;
                tenant.PreviousSubscriptionEndDate = tenant.SubscriptionEndDate;
            }

            tenant.TenantOwnerId = tenantOwnerId;
            tenant.Plan = SubscriptionPlan.Zincir;
            tenant.SubscriptionStartDate = owner.SubscriptionStartDate;
            tenant.SubscriptionEndDate = owner.SubscriptionEndDate;
            await _context.SaveChangesAsync();

            // Set TenantOwnerId for all users belonging to this tenant
            var users = await _context.Users
                .IgnoreQueryFilters()
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                .ToListAsync();

            foreach (var user in users)
            {
                user.TenantOwnerId = tenantOwnerId;
            }

            await _context.SaveChangesAsync();

            // Auto-upgrade tenant to Zincir plan and apply all Zincir features
            await _subscriptionService.ApplyPlanLimitsToTenantAsync(tenantId, SubscriptionPlan.Zincir);
            InvalidateTenantCache(tenantId);
        }

        public async Task UnassignTenantAsync(int tenantOwnerId, int tenantId)
        {
            var owner = await _context.TenantOwners.FirstOrDefaultAsync(o => o.Id == tenantOwnerId);
            if (owner == null) return;

            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId && t.TenantOwnerId == tenantOwnerId);

            if (tenant == null) return;

            var planToApply = SubscriptionPlan.Trial;
            tenant.TenantOwnerId = null;

            // Eski paket kontrolü
            if (tenant.PreviousSubscriptionEndDate > DateTime.UtcNow && tenant.PreviousPlan != null)
            {
                tenant.Plan = tenant.PreviousPlan.Value;
                tenant.SubscriptionStartDate = tenant.PreviousSubscriptionStartDate;
                tenant.SubscriptionEndDate = tenant.PreviousSubscriptionEndDate;
                planToApply = tenant.PreviousPlan.Value;
            }
            else
            {
                tenant.Plan = SubscriptionPlan.Trial;
                tenant.SubscriptionStartDate = null;
                tenant.SubscriptionEndDate = DateTime.UtcNow.AddSeconds(-1);
            }

            // Yedekleri temizle
            tenant.PreviousPlan = null;
            tenant.PreviousSubscriptionStartDate = null;
            tenant.PreviousSubscriptionEndDate = null;

            // Clear TenantOwnerId for all users belonging to this tenant
            var users = await _context.Users
                .IgnoreQueryFilters()
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                .ToListAsync();

            foreach (var user in users)
            {
                user.TenantOwnerId = null;
            }

            await _context.SaveChangesAsync();

            // Downgrade tenant to Ekip plan when removed from owner
            await _subscriptionService.ApplyPlanLimitsToTenantAsync(tenantId, planToApply);
            InvalidateTenantCache(tenantId);
        }

        public async Task DeleteAsync(int id)
        {
            var owner = await _context.TenantOwners
                .IgnoreQueryFilters()
                .Include(o => o.Tenants.Where(t => t.Status != DataStatus.Passive))
                .FirstOrDefaultAsync(o => o.Id == id);

            if (owner == null) return;

            if (owner.Tenants.Any())
                throw new InvalidOperationException("�nce �ubeleri patrondan ay�r�n.");

            // Clear TenantOwnerId on the owner's user account
            var user = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == owner.UserId);

            if (user != null)
            {
                user.TenantOwnerId = null;
            }

            _context.TenantOwners.Remove(owner);
            await _context.SaveChangesAsync();
        }

        private void InvalidateTenantCache(int tenantId)
        {
            _cache.Remove($"tenant_limits_{tenantId}");
            _cache.Remove($"tenant_features_{tenantId}");
        }

        public async Task ClearOwnerTenantAsync(int userId)
        {
            await _context.Users
                .IgnoreQueryFilters()
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.TenantId, (int?)null));
        }

        public async Task SetOwnerBranchAsync(int userId, int tenantId)
        {
            await _context.Users
                .IgnoreQueryFilters()
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.TenantId, (int?)tenantId));
        }
    }
}
