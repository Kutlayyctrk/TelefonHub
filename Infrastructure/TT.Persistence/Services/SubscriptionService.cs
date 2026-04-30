using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

using TT.Domain.Utilities;
namespace TT.Persistence.Services
{
    public class SubscriptionService : ISubscriptionService
    {
        private readonly AppDbContext _context;
        private readonly IAutoNotificationService _autoNotification;
        private readonly IAdminAlertService _adminAlert;

        public SubscriptionService(AppDbContext context, IAutoNotificationService autoNotification, IAdminAlertService adminAlert)
        {
            _context = context;
            _autoNotification = autoNotification;
            _adminAlert = adminAlert;
        }

        public async Task<TenantPaymentInfoDto?> GetTenantPaymentInfoAsync(int tenantId)
        {
            return await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new TenantPaymentInfoDto
                {
                    CompanyName = t.CompanyName,
                    Email = t.Email,
                    Phone = t.Phone,
                    Address = t.Address,
                    City = t.City,
                    OwnerSurname = t.OwnerSurname,
                    IdentityNumber = t.IdentityNumber
                })
                .FirstOrDefaultAsync();
        }

        public async Task SavePaymentTokenAsync(int tenantId, string token, int planDefinitionId)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant != null)
            {
                tenant.IyzicoPaymentToken = token;
                tenant.SubscriptionPlanDefinitionId = planDefinitionId;
                await _context.SaveChangesAsync();
            }
        }

        public async Task UpdateTenantPaymentIdentityAsync(int tenantId, string? ownerSurname, string? identityNumber)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant != null)
            {
                if (!string.IsNullOrWhiteSpace(ownerSurname))
                    tenant.OwnerSurname = ownerSurname.Trim();
                if (!string.IsNullOrWhiteSpace(identityNumber))
                    tenant.IdentityNumber = identityNumber.Trim();
                tenant.UpdatedDate = TTDateTime.Now;
                tenant.Status = DataStatus.Updated;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<TenantPaymentCallbackResult> ProcessPaymentCallbackAsync(string token, IIyzicoSubscriptionService iyzicoService)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.IyzicoPaymentToken == token);

            if (tenant == null)
                return new TenantPaymentCallbackResult { TenantFound = false };

            var result = await iyzicoService.RetrieveCheckoutFormResultAsync(token);

            // Clear the token regardless of result
            tenant.IyzicoPaymentToken = null;

            if (!result.Success)
            {
                await _context.SaveChangesAsync();
                return new TenantPaymentCallbackResult
                {
                    TenantFound = true,
                    PaymentSuccess = false,
                    ErrorMessage = result.ErrorMessage ?? "Ödeme başarısız oldu. Lütfen tekrar deneyin."
                };
            }

            // Payment successful — activate subscription
            tenant.IyzicoSubscriptionReferenceCode = result.SubscriptionReferenceCode;
            tenant.IyzicoCustomerReferenceCode = result.CustomerReferenceCode;
            tenant.SubscriptionStartDate = TTDateTime.Now;
            tenant.SubscriptionEndDate = TTDateTime.Now.AddMonths(1);
            tenant.BillingPeriod = BillingPeriod.Monthly;
            tenant.IsSubscriptionCancelled = false;
            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();

            // Apply plan limits based on the plan definition
            if (tenant.SubscriptionPlanDefinitionId.HasValue)
            {
                var planDef = await _context.SubscriptionPlanDefinitions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == tenant.SubscriptionPlanDefinitionId);

                if (planDef != null)
                {
                    await ApplyPlanLimitsToTenantAsync(tenant.Id, planDef.PlanType);
                }
            }

            // Auto-notification: Yonetici'ye abonelik aktiflestirildi bildirimi
            await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                "Abonelik Aktifle\u015ftirildi",
                "Aboneli\u011finiz ba\u015far\u0131yla aktifle\u015ftirildi. T\u00fcm \u00f6zelliklerden yararlanabilirsiniz.",
                NotificationType.Success,
                "/Profile");

            // Admin alert: new subscription payment
            await _adminAlert.SendAlertAsync(
                "Yeni Abonelik Ödemesi",
                "Abonelik Ödemesi Alındı",
                $"Firma: {tenant.CompanyName}\nE-posta: {tenant.Email}\nPlan: {tenant.Plan}\nBitiş: {tenant.SubscriptionEndDate:dd.MM.yyyy}");

            return new TenantPaymentCallbackResult
            {
                TenantFound = true,
                PaymentSuccess = true
            };
        }

        public async Task<bool> HasActiveSubscriptionAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            var tenant = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new { t.TenantOwnerId, t.Plan, t.TrialEndDate, t.SubscriptionEndDate })
                .FirstOrDefaultAsync();

            if (tenant == null)
                return true;

            // If tenant belongs to a TenantOwner, check the owner's subscription
            if (tenant.TenantOwnerId != null)
            {
                var owner = await _context.TenantOwners
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(o => o.Id == tenant.TenantOwnerId)
                    .Select(o => new { o.Plan, o.SubscriptionStartDate, o.SubscriptionEndDate })
                    .FirstOrDefaultAsync();

                return owner?.SubscriptionEndDate > TTDateTime.Now;
            }

            // No owner � check tenant's own subscription fields
            if (tenant.Plan == SubscriptionPlan.Trial)
                return tenant.TrialEndDate > TTDateTime.Now;

            // Solo, Ekip, Zincir all require active subscription dates
            return tenant.SubscriptionEndDate.HasValue
                   && tenant.SubscriptionEndDate.Value > TTDateTime.Now;
        }

        public async Task<SubscriptionInfoDto?> GetSubscriptionInfoAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            SubscriptionInfoDto? tenant = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => new SubscriptionInfoDto
                {
                    CompanyName = t.CompanyName,
                    Plan = t.Plan,
                    TrialEndDate = t.TrialEndDate,
                    SubscriptionStartDate = t.SubscriptionStartDate,
                    SubscriptionEndDate = t.SubscriptionEndDate,
                    PlanDisplayName = t.Plan.ToString(),
                    MaxUsers = t.MaxUsers,
                    MaxCustomers = t.MaxCustomers,
                    MaxRepairs = t.MaxRepairs,
                    HasReports = t.HasReports,
                    HasDetailedReports = t.HasDetailedReports,
                    HasExpenseManagement = t.HasExpenseManagement,
                    HasStaffRoles = t.HasStaffRoles,
                    HasStaffGoals = t.HasStaffGoals,
                    PrioritySupport = t.PrioritySupport,
                    SmsIncludedInPlan = t.SmsIncludedInPlan,
                    HasSmsPackage = t.HasSmsPackage,
                    SmsPackageStartDate = t.SmsPackageStartDate,
                    SmsPackageEndDate = t.SmsPackageEndDate,
                    IsSubscriptionCancelled = t.IsSubscriptionCancelled,
                    IyzicoSubscriptionReferenceCode = t.IyzicoSubscriptionReferenceCode,
                    IyzicoSmsSubscriptionReferenceCode = t.IyzicoSmsSubscriptionReferenceCode,
                    IsSmsCancelled = t.IsSmsCancelled
                })
                .FirstOrDefaultAsync();

            if (tenant != null)
            {
                SubscriptionPlanDefinition? planDef = await _context.SubscriptionPlanDefinitions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PlanType == tenant.Plan);

                if (planDef != null)
                {
                    tenant.PlanDisplayName = planDef.DisplayName;
                    tenant.MonthlyPrice = planDef.MonthlyPrice;
                    tenant.YearlyPrice = planDef.YearlyPrice;
                }
            }

            return tenant;
        }

        public async Task<SubscriptionPlanDefinition?> GetPlanDefinitionAsync(SubscriptionPlan planType)
        {
            return await _context.SubscriptionPlanDefinitions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PlanType == planType);
        }

        public async Task ApplyPlanLimitsToTenantAsync(int tenantId, SubscriptionPlan plan)
        {
            // Intentional: Tenant entity has no tenant query filter; IgnoreQueryFilters bypasses any other filters
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant == null) return;

            SubscriptionPlanDefinition? planDef = await _context.SubscriptionPlanDefinitions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PlanType == plan);

            if (planDef == null) return;

            tenant.Plan = plan;
            tenant.SubscriptionPlanDefinitionId = planDef.Id;

            // Apply limits from plan definition
            tenant.MaxUsers = planDef.MaxUsers;
            tenant.MaxCustomers = planDef.MaxCustomers;
            tenant.MaxRepairs = planDef.MaxRepairs;
            tenant.MaxDevices = planDef.MaxDevices;
            tenant.MaxBranches = planDef.MaxBranches;
            tenant.MaxSalesPersonnel = planDef.MaxSalesPersonnel;

            // Apply feature flags
            tenant.HasReports = planDef.HasReports;
            tenant.HasDetailedReports = planDef.HasDetailedReports;
            tenant.HasExpenseManagement = planDef.HasExpenseManagement;
            tenant.HasStaffRoles = planDef.HasStaffRoles;
            tenant.HasStaffGoals = planDef.HasStaffGoals;
            tenant.PrioritySupport = planDef.PrioritySupport;
            tenant.HasMobileBarcodeSales = planDef.HasMobileBarcodeSales;
            tenant.HasSuspiciousTransaction = planDef.HasSuspiciousTransaction;

            // Apply quotas
            tenant.MaxBarcodeLabels = planDef.MaxBarcodeLabels;
            tenant.MaxPDFCatalogs = planDef.MaxPDFCatalogs;
            tenant.ExtraBranchYearlyPrice = planDef.ExtraBranchYearlyPrice;

            // SMS quota logic:
            // - Solo/Trial: no SMS at all
            // - SmsIncludedInPlan (new Ekip/Zincir subscribers): SMS quota from plan definition, no separate package needed
            // - Legacy subscribers (SmsIncludedInPlan=false): require separate SMS package purchase
            if (plan == SubscriptionPlan.Solo || plan == SubscriptionPlan.Trial)
            {
                tenant.MaxSMS = null;
                tenant.SmsPerBranch = null;
                tenant.HasSmsPackage = false;
                tenant.SmsPackageStartDate = null;
                tenant.SmsPackageEndDate = null;
                tenant.SmsIncludedInPlan = false;
            }
            else if (tenant.SmsIncludedInPlan)
            {
                // New subscriber: SMS is bundled with the plan
                tenant.MaxSMS = planDef.MaxSMS ?? 250;
                tenant.SmsPerBranch = planDef.SmsPerBranch;
                tenant.HasSmsPackage = true;
            }
            else if (tenant.HasSmsPackage && tenant.SmsPackageEndDate.HasValue && tenant.SmsPackageEndDate.Value > TTDateTime.Now)
            {
                // Legacy subscriber with active SMS package
                tenant.MaxSMS = planDef.MaxSMS;
                tenant.SmsPerBranch = planDef.SmsPerBranch;
            }
            else
            {
                // Legacy subscriber without active SMS package
                tenant.MaxSMS = null;
                tenant.SmsPerBranch = null;
            }

            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = Domain.Enums.DataStatus.Updated;

            await _context.SaveChangesAsync();
        }

        public async Task<(bool Success, string? ErrorMessage)> CancelSubscriptionAsync(int tenantId, IIyzicoSubscriptionService iyzicoService)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant == null)
                return (false, "Kirac\u0131 bilgisi bulunamad\u0131.");

            if (tenant.Plan == SubscriptionPlan.Trial)
                return (false, "Trial aboneli\u011fi iptal edilemez.");

            if (tenant.IsSubscriptionCancelled)
                return (false, "Aboneli\u011finiz zaten iptal edilmi\u015f.");

            // Cancel on iyzico side
            if (!string.IsNullOrEmpty(tenant.IyzicoSubscriptionReferenceCode))
            {
                var cancelled = await iyzicoService.CancelSubscriptionAsync(tenant.IyzicoSubscriptionReferenceCode);
                if (!cancelled)
                    return (false, "iyzico \u00fczerinde iptal i\u015flemi ba\u015far\u0131s\u0131z oldu. L\u00fctfen tekrar deneyin.");
            }

            tenant.IsSubscriptionCancelled = true;
            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = DataStatus.Updated;
            await _context.SaveChangesAsync();

            await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                "Abonelik \u0130ptal Edildi",
                $"Aboneli\u011finiz iptal edildi. {tenant.SubscriptionEndDate:dd MMMM yyyy} tarihine kadar kullanmaya devam edebilirsiniz.",
                NotificationType.Warning,
                "/Subscription/Renew");

            // Admin alert: subscription cancelled
            await _adminAlert.SendAlertAsync(
                "Abonelik İptali",
                "Bir Kullanıcı Aboneliğini İptal Etti",
                $"Firma: {tenant.CompanyName}\nE-posta: {tenant.Email}\nPlan: {tenant.Plan}\nBitiş: {tenant.SubscriptionEndDate:dd.MM.yyyy}");

            return (true, null);
        }

        public async Task<bool> ProcessWebhookOrderAsync(string subscriptionReferenceCode, string orderStatus)
        {
            // Check plan subscription first
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.IyzicoSubscriptionReferenceCode == subscriptionReferenceCode);

            if (tenant != null)
            {
                if (orderStatus == "SUCCESS")
                {
                    var baseDate = tenant.SubscriptionEndDate.HasValue && tenant.SubscriptionEndDate.Value > TTDateTime.Now
                        ? tenant.SubscriptionEndDate.Value
                        : TTDateTime.Now;

                    tenant.SubscriptionEndDate = baseDate.AddMonths(1);
                    tenant.UpdatedDate = TTDateTime.Now;
                    tenant.Status = DataStatus.Updated;

                    await _context.SaveChangesAsync();

            await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                        "Abonelik Yenilendi",
                        "Ayl\u0131k abonelik \u00f6demeniz ba\u015far\u0131yla al\u0131nd\u0131. Aboneli\u011finiz uzat\u0131ld\u0131.",
                        NotificationType.Success,
                        "/Profile");

                    // Admin alert: subscription webhook renewal
                    await _adminAlert.SendAlertAsync(
                        "Abonelik Yenilendi (Webhook)",
                        "Abonelik Otomatik Yenilendi",
                        $"Firma: {tenant.CompanyName}\nE-posta: {tenant.Email}\nPlan: {tenant.Plan}\nBitiş: {tenant.SubscriptionEndDate:dd.MM.yyyy}");
                }
                else
                {
                    await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                        "Abonelik \u00d6deme Ba\u015far\u0131s\u0131z",
                        "Ayl\u0131k abonelik \u00f6demeniz al\u0131namad\u0131. L\u00fctfen kart bilgilerinizi kontrol edin.",
                        NotificationType.Warning,
                        "/Subscription/Renew");
                }

                return true;
            }

            // Check SMS subscription
            var smsTenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.IyzicoSmsSubscriptionReferenceCode == subscriptionReferenceCode);

            if (smsTenant != null)
            {
                if (orderStatus == "SUCCESS")
                {
                    var baseDate = smsTenant.SmsPackageEndDate.HasValue && smsTenant.SmsPackageEndDate.Value > TTDateTime.Now
                        ? smsTenant.SmsPackageEndDate.Value
                        : TTDateTime.Now;

                    smsTenant.SmsPackageEndDate = baseDate.AddMonths(1);
                    smsTenant.UpdatedDate = TTDateTime.Now;
                    smsTenant.Status = DataStatus.Updated;

                    await _context.SaveChangesAsync();

            await _autoNotification.SendToRoleAsync(smsTenant.Id, TenantRole.Yonetici,
                        "SMS Paketi Yenilendi",
                        "Ayl\u0131k SMS paketi \u00f6demeniz ba\u015far\u0131yla al\u0131nd\u0131. SMS paketiniz uzat\u0131ld\u0131.",
                        NotificationType.Success,
                        "/Subscription/SmsPackage");

                    // Admin alert: SMS webhook renewal
                    await _adminAlert.SendAlertAsync(
                        "SMS Paketi Yenilendi (Webhook)",
                        "SMS Paketi Otomatik Yenilendi",
                        $"Firma: {smsTenant.CompanyName}\nE-posta: {smsTenant.Email}\nSMS Bitiş: {smsTenant.SmsPackageEndDate:dd.MM.yyyy}");
                }
                else
                {
                    await _autoNotification.SendToRoleAsync(smsTenant.Id, TenantRole.Yonetici,
                        "SMS Paketi \u00d6deme Ba\u015far\u0131s\u0131z",
                        "Ayl\u0131k SMS paketi \u00f6demeniz al\u0131namad\u0131. L\u00fctfen kart bilgilerinizi kontrol edin.",
                        NotificationType.Warning,
                        "/Subscription/SmsPackage");
                }

                return true;
            }

            return false;
        }

        // ── SMS Package (iyzico) ─────────────────────────────────────

        public async Task SaveSmsPaymentTokenAsync(int tenantId, string token)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant != null)
            {
                tenant.IyzicoSmsPaymentToken = token;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<TenantPaymentCallbackResult> ProcessSmsPaymentCallbackAsync(string token, IIyzicoSubscriptionService iyzicoService)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.IyzicoSmsPaymentToken == token);

            if (tenant == null)
                return new TenantPaymentCallbackResult { TenantFound = false };

            var result = await iyzicoService.RetrieveCheckoutFormResultAsync(token);

            tenant.IyzicoSmsPaymentToken = null;

            if (!result.Success)
            {
                await _context.SaveChangesAsync();
                return new TenantPaymentCallbackResult
                {
                    TenantFound = true,
                    PaymentSuccess = false,
                    ErrorMessage = result.ErrorMessage ?? "\u00d6deme ba\u015far\u0131s\u0131z oldu. L\u00fctfen tekrar deneyin."
                };
            }

            // Payment successful — activate SMS package
            tenant.IyzicoSmsSubscriptionReferenceCode = result.SubscriptionReferenceCode;
            tenant.HasSmsPackage = true;
            tenant.SmsPackageStartDate = TTDateTime.Now;
            tenant.SmsPackageEndDate = TTDateTime.Now.AddMonths(1);
            tenant.IsSmsCancelled = false;
            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = DataStatus.Updated;

            // Activate SMS quota from plan definition
            SubscriptionPlanDefinition? planDef = await _context.SubscriptionPlanDefinitions
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PlanType == tenant.Plan);

            if (planDef != null)
            {
                tenant.MaxSMS = planDef.MaxSMS ?? 250;
                tenant.SmsPerBranch = planDef.SmsPerBranch;
            }
            else
            {
                tenant.MaxSMS = 250;
            }

            await _context.SaveChangesAsync();

            await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                "SMS Paketi Aktifle\u015ftirildi",
                "SMS paketiniz ba\u015far\u0131yla aktifle\u015ftirildi. M\u00fc\u015fterilerinize otomatik SMS g\u00f6nderilecektir.",
                NotificationType.Success,
                "/Subscription/SmsPackage");

            // Admin alert: SMS package purchased
            await _adminAlert.SendAlertAsync(
                "Yeni SMS Paketi Ödemesi",
                "SMS Paketi Satın Alındı",
                $"Firma: {tenant.CompanyName}\nE-posta: {tenant.Email}\nPlan: {tenant.Plan}\nSMS Bitiş: {tenant.SmsPackageEndDate:dd.MM.yyyy}");

            return new TenantPaymentCallbackResult
            {
                TenantFound = true,
                PaymentSuccess = true
            };
        }

        public async Task<(bool Success, string? ErrorMessage)> CancelSmsSubscriptionAsync(int tenantId, IIyzicoSubscriptionService iyzicoService)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant == null)
                return (false, "Kirac\u0131 bilgisi bulunamad\u0131.");

            if (!tenant.HasSmsPackage)
                return (false, "Aktif SMS paketiniz bulunmuyor.");

            if (tenant.IsSmsCancelled)
                return (false, "SMS paketiniz zaten iptal edilmi\u015f.");

            if (!string.IsNullOrEmpty(tenant.IyzicoSmsSubscriptionReferenceCode))
            {
                var cancelled = await iyzicoService.CancelSubscriptionAsync(tenant.IyzicoSmsSubscriptionReferenceCode);
                if (!cancelled)
                    return (false, "iyzico \u00fczerinde SMS iptal i\u015flemi ba\u015far\u0131s\u0131z oldu. L\u00fctfen tekrar deneyin.");
            }

            tenant.IsSmsCancelled = true;
            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = DataStatus.Updated;
            await _context.SaveChangesAsync();

            await _autoNotification.SendToRoleAsync(tenant.Id, TenantRole.Yonetici,
                "SMS Paketi \u0130ptal Edildi",
                $"SMS paketiniz iptal edildi. {tenant.SmsPackageEndDate:dd MMMM yyyy} tarihine kadar kullanmaya devam edebilirsiniz.",
                NotificationType.Warning,
                "/Subscription/SmsPackage");

            // Admin alert: SMS package cancelled
            await _adminAlert.SendAlertAsync(
                "SMS Paketi İptali",
                "Bir Kullanıcı SMS Paketini İptal Etti",
                $"Firma: {tenant.CompanyName}\nE-posta: {tenant.Email}\nSMS Bitiş: {tenant.SmsPackageEndDate:dd.MM.yyyy}");

            return (true, null);
        }
    }
}
