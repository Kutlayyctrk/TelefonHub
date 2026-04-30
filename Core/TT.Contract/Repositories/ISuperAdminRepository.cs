using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Contract.Repositories
{
    /// <summary>
    /// Provides cross-tenant (unfiltered) data access for SuperAdmin operations.
    /// All methods bypass tenant query filters intentionally.
    /// </summary>
    public interface ISuperAdminRepository
    {
        // ?? Tenant Queries ??????????????????????????????????????

        Task<Tenant?> GetTenantByIdUnfilteredAsync(int tenantId);

        Task<List<DateTime>> GetTenantCreatedDatesAsync();

        Task<List<Tenant>> GetAllTenantsOrderedByCreatedDateAsync();

        // ?? Tenant Count Queries ????????????????????????????????

        Task<int> CountAllTenantsAsync();

        Task<int> CountActiveSubscriptionsAsync(DateTime now);

        Task<int> CountTrialUsersAsync(DateTime now);

        Task<int> CountExpiredTrialsAsync(DateTime now);

        Task<int> CountTenantsCreatedInRangeAsync(DateTime start, DateTime end);

        Task<int> CountAllExpiredTenantsAsync(DateTime now);

        Task<int> CountMonthlySubscribersAsync(DateTime now);

        Task<int> CountYearlySubscribersAsync(DateTime now);

        Task<int> CountExpiredUsersAsync(DateTime now);

        // ?? Tenant Projected Queries ????????????????????????????

        Task<List<RecentTenantResult>> GetRecentTenantsAsync(int count, DateTime now);

        Task<List<ExpiringTrialResult>> GetExpiringTrialsAsync(DateTime now, DateTime deadline);

        Task<List<ExpiredSubscriptionTenantResult>> GetExpiredSubscriptionTenantsAsync(DateTime now);

        Task<List<ExpiredTrialTenantResult>> GetExpiredTrialTenantsAsync(DateTime now);

        // ?? Subscription Renewal Request Queries ????????????????

        Task<int> CountPendingRenewalRequestsAsync();

        Task<string?> GetLatestPromoCodeForTenantAsync(int tenantId);
        Task<Dictionary<int, string?>> GetLatestPromoCodesForTenantsAsync(IEnumerable<int> tenantIds);

        Task<bool> HasApprovedRenewalAfterDateAsync(int tenantId, DateTime afterDate);

        Task<bool> HasAnyApprovedRenewalAsync(int tenantId);

        Task<List<SubscriptionRenewalRequest>> GetApprovedRenewalRequestsWithTenantAsync(DateTime start, DateTime end);

        Task<List<SubscriptionRenewalRequest>> GetApprovedRenewalRequestsAsync(DateTime start, DateTime end);

        Task<int> CountApprovedRenewalsInRangeAsync(DateTime start, DateTime end);

        // ?? Subscription Plan Definitions ???????????????????????

        Task<List<SubscriptionPlanDefinition>> GetAllPlanDefinitionsAsync();
        Task<SubscriptionPlanDefinition?> GetPlanDefinitionByTypeAsync(SubscriptionPlan planType);
        void UpdatePlanDefinition(SubscriptionPlanDefinition entity);

        // ?? Promo Code Analytics ????????????????????????????????

        Task<List<PromoCodeAnalyticsResult>> GetPromoCodeAnalyticsAsync();

        Task<Dictionary<string, decimal>> GetPromoCodeDiscountPercentsAsync();

        // ?? Passive Records (cross-tenant) ??????????????????????

        Task<List<PassiveRecordResult>> GetPassiveCustomersAsync();
        Task<List<PassiveRecordResult>> GetPassiveSuppliersAsync();
        Task<List<PassiveRecordResult>> GetPassivePartsAsync();
        Task<List<PassiveRecordResult>> GetPassiveAccessoriesAsync();
        Task<List<PassiveRecordResult>> GetPassiveUsersAsync();
        Task<List<PassiveRecordResult>> GetPassiveRepairsAsync();
        Task<List<PassiveRecordResult>> GetPassiveDevicesAsync();
        Task<List<PassiveRecordResult>> GetPassivePurchasesAsync();

        // ?? Hard Delete (cross-tenant) ??????????????????????????

        Task<Customer?> GetPassiveCustomerAsync(int id);
        Task<bool> CustomerHasRepairsAsync(int customerId);
        void RemoveCustomer(Customer entity);

        Task<Supplier?> GetPassiveSupplierAsync(int id);
        Task<bool> SupplierHasPurchasesAsync(int supplierId);
        void RemoveSupplier(Supplier entity);

        Task<Part?> GetPassivePartAsync(int id);
        Task<bool> PartUsedInRepairsAsync(int partId);
        void RemovePart(Part entity);

        Task<Accessory?> GetPassiveAccessoryAsync(int id);
        void RemoveAccessory(Accessory entity);

        Task<ApplicationUser?> GetPassiveUserAsync(int id);
        Task<bool> UserHasCreatedOtherUsersAsync(int userId);
        void RemoveUser(ApplicationUser entity);

        Task<Repair?> GetPassiveRepairAsync(int id);
        Task<bool> RepairHasItemsAsync(int repairId);
        void RemoveRepair(Repair entity);

        Task<Device?> GetPassiveDeviceAsync(int id);
        void RemoveDevice(Device entity);

        Task<Purchase?> GetPassivePurchaseAsync(int id);
        void RemovePurchase(Purchase entity);

        void RemoveTenant(Tenant entity);
        Task DeleteAllTenantDataAsync(int tenantId);

        // ?? Save Changes ????????????????????????????????????????

        Task SaveChangesAsync();
    }
}
