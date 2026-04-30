using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class SuperAdminRepository : ISuperAdminRepository
    {
        private readonly AppDbContext _context;

        public SuperAdminRepository(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Tenant> ActiveTenantsUnfiltered()
        {
            return _context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.Status != DataStatus.Passive);
        }

        private IQueryable<SubscriptionRenewalRequest> ApprovedRenewalRequestsUnfiltered()
        {
            return _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => r.Status != DataStatus.Passive && r.RequestStatus == RenewalRequestStatus.Approved);
        }

        // ?? Tenant Queries ??????????????????????????????????????

        public async Task<Tenant?> GetTenantByIdUnfilteredAsync(int tenantId)
        {
            return await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);
        }

        public async Task<List<DateTime>> GetTenantCreatedDatesAsync()
        {
            return await ActiveTenantsUnfiltered()
                .Select(t => t.CreatedDate)
                .ToListAsync();
        }

        public async Task<List<Tenant>> GetAllTenantsOrderedByCreatedDateAsync()
        {
            return await _context.Tenants
                .IgnoreQueryFilters()
                .OrderByDescending(t => t.CreatedDate)
                .ToListAsync();
        }

        // ?? Tenant Count Queries ????????????????????????????????

        public async Task<int> CountAllTenantsAsync()
        {
            return await ActiveTenantsUnfiltered().CountAsync();
        }

        public async Task<int> CountActiveSubscriptionsAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.Plan != SubscriptionPlan.Trial
                && t.SubscriptionEndDate.HasValue
                && t.SubscriptionEndDate.Value > now);
        }

        public async Task<int> CountTrialUsersAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.Plan == SubscriptionPlan.Trial
                && t.TrialEndDate > now);
        }

        public async Task<int> CountExpiredTrialsAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.Plan == SubscriptionPlan.Trial
                && t.TrialEndDate <= now);
        }

        public async Task<int> CountTenantsCreatedInRangeAsync(DateTime start, DateTime end)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.CreatedDate >= start && t.CreatedDate < end);
        }

        public async Task<int> CountAllExpiredTenantsAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                (t.Plan == SubscriptionPlan.Trial && t.TrialEndDate <= now)
                || (t.Plan != SubscriptionPlan.Trial && t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value <= now));
        }

        public async Task<int> CountMonthlySubscribersAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.Plan != SubscriptionPlan.Trial
                && t.BillingPeriod == BillingPeriod.Monthly
                && t.SubscriptionEndDate.HasValue
                && t.SubscriptionEndDate.Value > now);
        }

        public async Task<int> CountYearlySubscribersAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                t.Plan != SubscriptionPlan.Trial
                && t.BillingPeriod == BillingPeriod.Annual
                && t.SubscriptionEndDate.HasValue
                && t.SubscriptionEndDate.Value > now);
        }

        public async Task<int> CountExpiredUsersAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered().CountAsync(t =>
                (t.Plan == SubscriptionPlan.Trial && t.TrialEndDate <= now)
                || (t.Plan != SubscriptionPlan.Trial && t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value <= now));
        }

        // ?? Tenant Projected Queries ????????????????????????????

        public async Task<List<RecentTenantResult>> GetRecentTenantsAsync(int count, DateTime now)
        {
            return await ActiveTenantsUnfiltered()
                .OrderByDescending(t => t.CreatedDate)
                .Take(count)
                .Select(t => new RecentTenantResult
                {
                    Id = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    RegistrationDate = t.CreatedDate,
                    Status = t.Status == DataStatus.Passive ? "Ask�ya Al�nd�"
                        : t.Plan != SubscriptionPlan.Trial
                            ? (t.SubscriptionEndDate.HasValue && t.SubscriptionEndDate.Value > now
                                ? "Aktif Abonelik"
                                : "Abonelik Sona Erdi")
                            : (t.TrialEndDate > now ? "Deneme" : "Deneme Sona Erdi")
                })
                .ToListAsync();
        }

        public async Task<List<ExpiringTrialResult>> GetExpiringTrialsAsync(DateTime now, DateTime deadline)
        {
            return await ActiveTenantsUnfiltered()
                .Where(t => t.Plan == SubscriptionPlan.Trial
                    && t.TrialEndDate > now
                    && t.TrialEndDate <= deadline)
                .OrderBy(t => t.TrialEndDate)
                .Select(t => new ExpiringTrialResult
                {
                    Id = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    TrialEndDate = t.TrialEndDate,
                    DaysRemaining = (int)Math.Ceiling((t.TrialEndDate - now).TotalDays)
                })
                .ToListAsync();
        }

        public async Task<List<ExpiredSubscriptionTenantResult>> GetExpiredSubscriptionTenantsAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered()
                .Where(t =>
                    t.Plan != SubscriptionPlan.Trial
                    && t.SubscriptionEndDate.HasValue
                    && t.SubscriptionEndDate.Value <= now)
                .OrderByDescending(t => t.SubscriptionEndDate)
                .Select(t => new ExpiredSubscriptionTenantResult
                {
                    Id = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    SubscriptionEndDate = t.SubscriptionEndDate!.Value
                })
                .ToListAsync();
        }

        public async Task<List<ExpiredTrialTenantResult>> GetExpiredTrialTenantsAsync(DateTime now)
        {
            return await ActiveTenantsUnfiltered()
                .Where(t =>
                    t.Plan == SubscriptionPlan.Trial
                    && t.TrialEndDate <= now)
                .OrderByDescending(t => t.TrialEndDate)
                .Select(t => new ExpiredTrialTenantResult
                {
                    Id = t.Id,
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    TrialEndDate = t.TrialEndDate
                })
                .ToListAsync();
        }

        // ?? Subscription Renewal Request Queries ????????????????

        public async Task<int> CountPendingRenewalRequestsAsync()
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .CountAsync(r => r.RequestStatus == RenewalRequestStatus.Pending && r.Status != DataStatus.Passive);
        }

        public async Task<string?> GetLatestPromoCodeForTenantAsync(int tenantId)
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => r.TenantId == tenantId
                    && r.AppliedPromoCode != null
                    && r.Status != DataStatus.Passive)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => r.AppliedPromoCode)
                .FirstOrDefaultAsync();
        }

        public async Task<Dictionary<int, string?>> GetLatestPromoCodesForTenantsAsync(IEnumerable<int> tenantIds)
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => tenantIds.Contains(r.TenantId)
                    && r.AppliedPromoCode != null
                    && r.Status != DataStatus.Passive)
                .GroupBy(r => r.TenantId)
                .Select(g => new
                {
                    TenantId = g.Key,
                    PromoCode = g.OrderByDescending(r => r.RequestDate).Select(r => r.AppliedPromoCode).FirstOrDefault()
                })
                .ToDictionaryAsync(x => x.TenantId, x => x.PromoCode);
        }

        public async Task<bool> HasApprovedRenewalAfterDateAsync(int tenantId, DateTime afterDate)
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .AnyAsync(r =>
                    r.TenantId == tenantId
                    && r.RequestStatus == RenewalRequestStatus.Approved
                    && r.Status != DataStatus.Passive
                    && r.ApprovedDate.HasValue
                    && r.ApprovedDate.Value > afterDate);
        }

        public async Task<bool> HasAnyApprovedRenewalAsync(int tenantId)
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .AnyAsync(r =>
                    r.TenantId == tenantId
                    && r.RequestStatus == RenewalRequestStatus.Approved
                    && r.Status != DataStatus.Passive);
        }

        public async Task<List<SubscriptionRenewalRequest>> GetApprovedRenewalRequestsWithTenantAsync(DateTime start, DateTime end)
        {
            return await ApprovedRenewalRequestsUnfiltered()
                .Where(r => r.ApprovedDate.HasValue && r.ApprovedDate.Value >= start && r.ApprovedDate.Value <= end)
                .Include(r => r.Tenant)
                .ToListAsync();
        }

        public async Task<List<SubscriptionRenewalRequest>> GetApprovedRenewalRequestsAsync(DateTime start, DateTime end)
        {
            return await ApprovedRenewalRequestsUnfiltered()
                .Where(r => r.ApprovedDate.HasValue && r.ApprovedDate.Value >= start && r.ApprovedDate.Value < end)
                .ToListAsync();
        }

        public async Task<int> CountApprovedRenewalsInRangeAsync(DateTime start, DateTime end)
        {
            return await ApprovedRenewalRequestsUnfiltered()
                .CountAsync(r => r.ApprovedDate.HasValue && r.ApprovedDate.Value >= start && r.ApprovedDate.Value <= end);
        }

        // ?? Subscription Plan Definitions ???????????????????????

        public async Task<List<SubscriptionPlanDefinition>> GetAllPlanDefinitionsAsync()
        {
            return await _context.SubscriptionPlanDefinitions
                .ToListAsync();
        }

        public async Task<SubscriptionPlanDefinition?> GetPlanDefinitionByTypeAsync(SubscriptionPlan planType)
        {
            return await _context.SubscriptionPlanDefinitions
                .FirstOrDefaultAsync(p => p.PlanType == planType);
        }

        public void UpdatePlanDefinition(SubscriptionPlanDefinition entity)
        {
            _context.SubscriptionPlanDefinitions.Update(entity);
        }

        // ?? Promo Code Analytics ????????????????????????????????

        public async Task<List<PromoCodeAnalyticsResult>> GetPromoCodeAnalyticsAsync()
        {
            return await _context.PromoCodes
                .Where(p => p.Status != DataStatus.Passive && p.CurrentUsageCount > 0)
                .OrderByDescending(p => p.CurrentUsageCount)
                .Select(p => new PromoCodeAnalyticsResult
                {
                    Code = p.Code,
                    UsageCount = p.CurrentUsageCount,
                    TotalDiscountAmount = p.Usages
                        .Where(u => u.Status != DataStatus.Passive)
                        .Count() * (_context.SubscriptionPlanDefinitions
                            .Where(d => d.Name == "Ekip")
                            .Select(d => d.YearlyPrice)
                            .FirstOrDefault()) * p.DiscountPercent / 100m
                })
                .ToListAsync();
        }

        public async Task<Dictionary<string, decimal>> GetPromoCodeDiscountPercentsAsync()
        {
            return await _context.PromoCodes
                .Where(p => p.Status != DataStatus.Passive)
                .ToDictionaryAsync(p => p.Code, p => p.DiscountPercent);
        }

        // ?? Passive Records (cross-tenant) ??????????????????????

        public async Task<List<PassiveRecordResult>> GetPassiveCustomersAsync()
        {
            return await _context.Customers
                .IgnoreQueryFilters()
                .Where(c => c.Status == DataStatus.Passive)
                .Select(c => new PassiveRecordResult
                {
                    Id = c.Id,
                    DisplayName = c.FullName,
                    TenantName = c.Tenant.CompanyName,
                    PassiveDate = c.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassiveSuppliersAsync()
        {
            return await _context.Suppliers
                .IgnoreQueryFilters()
                .Where(s => s.Status == DataStatus.Passive)
                .Select(s => new PassiveRecordResult
                {
                    Id = s.Id,
                    DisplayName = s.CompanyName,
                    TenantName = s.Tenant.CompanyName,
                    PassiveDate = s.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassivePartsAsync()
        {
            return await _context.Parts
                .IgnoreQueryFilters()
                .Where(p => p.Status == DataStatus.Passive)
                .Select(p => new PassiveRecordResult
                {
                    Id = p.Id,
                    DisplayName = p.Name,
                    TenantName = p.Tenant.CompanyName,
                    PassiveDate = p.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassiveAccessoriesAsync()
        {
            return await _context.Accessories
                .IgnoreQueryFilters()
                .Where(a => a.Status == DataStatus.Passive)
                .Select(a => new PassiveRecordResult
                {
                    Id = a.Id,
                    DisplayName = a.Name,
                    TenantName = a.Tenant.CompanyName,
                    PassiveDate = a.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassiveUsersAsync()
        {
            return await _context.Users
                .IgnoreQueryFilters()
                .Where(u => u.Status == DataStatus.Passive && u.TenantId != null)
                .Select(u => new PassiveRecordResult
                {
                    Id = u.Id,
                    DisplayName = u.FullName,
                    TenantName = u.Tenant != null ? u.Tenant.CompanyName : "-",
                    PassiveDate = u.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassiveRepairsAsync()
        {
            return await _context.Repairs
                .IgnoreQueryFilters()
                .Where(r => r.Status == DataStatus.Passive)
                .Select(r => new PassiveRecordResult
                {
                    Id = r.Id,
                    DisplayName = "#" + r.Id + " - " + r.Customer.FullName,
                    TenantName = r.Tenant.CompanyName,
                    PassiveDate = r.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassiveDevicesAsync()
        {
            return await _context.Devices
                .IgnoreQueryFilters()
                .Where(d => d.Status == DataStatus.Passive)
                .Select(d => new PassiveRecordResult
                {
                    Id = d.Id,
                    DisplayName = d.IMEI ?? ("#" + d.Id),
                    TenantName = d.Tenant.CompanyName,
                    PassiveDate = d.PassiveDate
                })
                .ToListAsync();
        }

        public async Task<List<PassiveRecordResult>> GetPassivePurchasesAsync()
        {
            return await _context.Purchases
                .IgnoreQueryFilters()
                .Where(p => p.Status == DataStatus.Passive)
                .Select(p => new PassiveRecordResult
                {
                    Id = p.Id,
                    DisplayName = "Al\u0131m #" + p.Id + " - " + p.PurchaseType,
                    TenantName = p.Tenant.CompanyName,
                    PassiveDate = p.PassiveDate
                })
                .ToListAsync();
        }

        // ?? Hard Delete (cross-tenant) ??????????????????????????

        public async Task<Customer?> GetPassiveCustomerAsync(int id)
        {
            return await _context.Customers.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id && c.Status == DataStatus.Passive);
        }

        public async Task<bool> CustomerHasRepairsAsync(int customerId)
        {
            return await _context.Repairs.IgnoreQueryFilters()
                .AnyAsync(r => r.CustomerId == customerId);
        }

        public void RemoveCustomer(Customer entity) => _context.Customers.Remove(entity);

        public async Task<Supplier?> GetPassiveSupplierAsync(int id)
        {
            return await _context.Suppliers.IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == id && s.Status == DataStatus.Passive);
        }

        public async Task<bool> SupplierHasPurchasesAsync(int supplierId)
        {
            return await _context.Purchases.IgnoreQueryFilters()
                .AnyAsync(p => p.SupplierId == supplierId);
        }

        public void RemoveSupplier(Supplier entity) => _context.Suppliers.Remove(entity);

        public async Task<Part?> GetPassivePartAsync(int id)
        {
            return await _context.Parts.IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.Id == id && p.Status == DataStatus.Passive);
        }

        public async Task<bool> PartUsedInRepairsAsync(int partId)
        {
            return await _context.RepairItems.IgnoreQueryFilters()
                .AnyAsync(ri => ri.PartId == partId);
        }

        public void RemovePart(Part entity) => _context.Parts.Remove(entity);

        public async Task<Accessory?> GetPassiveAccessoryAsync(int id)
        {
            return await _context.Accessories.IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.Id == id && a.Status == DataStatus.Passive);
        }

        public void RemoveAccessory(Accessory entity) => _context.Accessories.Remove(entity);

        public async Task<ApplicationUser?> GetPassiveUserAsync(int id)
        {
            return await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == id && u.Status == DataStatus.Passive && u.TenantId != null);
        }

        public async Task<bool> UserHasCreatedOtherUsersAsync(int userId)
        {
            return await _context.Users.IgnoreQueryFilters()
                .AnyAsync(u => u.CreatedByUserId == userId);
        }

        public void RemoveUser(ApplicationUser entity) => _context.Users.Remove(entity);

        public async Task<Repair?> GetPassiveRepairAsync(int id)
        {
            return await _context.Repairs.IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == id && r.Status == DataStatus.Passive);
        }

        public async Task<bool> RepairHasItemsAsync(int repairId)
        {
            return await _context.RepairItems.IgnoreQueryFilters()
                .AnyAsync(ri => ri.RepairId == repairId);
        }

        public void RemoveRepair(Repair entity) => _context.Repairs.Remove(entity);

        public async Task<Device?> GetPassiveDeviceAsync(int id)
        {
            return await _context.Devices.IgnoreQueryFilters()
                .FirstOrDefaultAsync(d => d.Id == id && d.Status == DataStatus.Passive);
        }

        public void RemoveDevice(Device entity) => _context.Devices.Remove(entity);

        public async Task<Purchase?> GetPassivePurchaseAsync(int id)
        {
            return await _context.Purchases.IgnoreQueryFilters()
                .Include(p => p.PurchaseItems)
                .FirstOrDefaultAsync(p => p.Id == id && p.Status == DataStatus.Passive);
        }

        public void RemovePurchase(Purchase entity)
        {
            if (entity.PurchaseItems != null && entity.PurchaseItems.Any())
                _context.PurchaseItems.RemoveRange(entity.PurchaseItems);
            _context.Purchases.Remove(entity);
        }

        public void RemoveTenant(Tenant entity) => _context.Tenants.Remove(entity);

        public async Task DeleteAllTenantDataAsync(int tenantId)
        {
            // Child items first (FK dependencies)
            var repairIds = _context.Repairs.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).Select(x => x.Id);
            _context.RepairItems.RemoveRange(_context.RepairItems.IgnoreQueryFilters().Where(x => repairIds.Contains(x.RepairId)));

            var saleIds = _context.Sales.IgnoreQueryFilters().Where(x => x.TenantId == tenantId).Select(x => x.Id);
            _context.SaleStaffAssignments.RemoveRange(_context.SaleStaffAssignments.IgnoreQueryFilters().Where(x => saleIds.Contains(x.SaleId)));
            _context.SaleItems.RemoveRange(_context.SaleItems.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));

            _context.PurchaseItems.RemoveRange(_context.PurchaseItems.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));

            var notificationIds = _context.Notifications.IgnoreQueryFilters().Where(x => x.TargetTenantId == tenantId).Select(x => x.Id);
            _context.NotificationReads.RemoveRange(_context.NotificationReads.IgnoreQueryFilters().Where(x => notificationIds.Contains(x.NotificationId)));

            // Parent entities
            _context.Repairs.RemoveRange(_context.Repairs.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Sales.RemoveRange(_context.Sales.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Devices.RemoveRange(_context.Devices.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Customers.RemoveRange(_context.Customers.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Parts.RemoveRange(_context.Parts.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.PartCategories.RemoveRange(_context.PartCategories.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Accessories.RemoveRange(_context.Accessories.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.AccessoryCategories.RemoveRange(_context.AccessoryCategories.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Suppliers.RemoveRange(_context.Suppliers.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Expenses.RemoveRange(_context.Expenses.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Purchases.RemoveRange(_context.Purchases.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.Notifications.RemoveRange(_context.Notifications.IgnoreQueryFilters().Where(x => x.TargetTenantId == tenantId));

            _context.SubscriptionRenewalRequests.RemoveRange(_context.SubscriptionRenewalRequests.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.TenantFeedbacks.RemoveRange(_context.TenantFeedbacks.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.PromoCodeUsages.RemoveRange(_context.PromoCodeUsages.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.DeviceBrands.RemoveRange(_context.DeviceBrands.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.DeviceModels.RemoveRange(_context.DeviceModels.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));

            // Additional tenant-level tables
            _context.StaffNumbers.RemoveRange(_context.StaffNumbers.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.MonthlyTargets.RemoveRange(_context.MonthlyTargets.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.QuickSaleAccessories.RemoveRange(_context.QuickSaleAccessories.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.WasteRecords.RemoveRange(_context.WasteRecords.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.SaleDrafts.RemoveRange(_context.SaleDrafts.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));
            _context.TenantSeedHistories.RemoveRange(_context.TenantSeedHistories.IgnoreQueryFilters().Where(x => x.TenantId == tenantId));

            await Task.CompletedTask;
        }

        // ?? Save Changes ????????????????????????????????????????

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}


