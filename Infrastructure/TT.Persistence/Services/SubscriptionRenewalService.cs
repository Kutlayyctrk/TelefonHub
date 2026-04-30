using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Notification;
using TT.Application.DTOs.SubscriptionRenewal;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

using TT.Domain.Utilities;
namespace TT.Persistence.Services
{
    public class SubscriptionRenewalService : ISubscriptionRenewalService
    {
        private readonly AppDbContext _context;
        private readonly INotificationService _notificationService;
        private readonly ISubscriptionService _subscriptionService;
        private readonly IPromoCodeService _promoCodeService;
        private readonly IAdminAlertService _adminAlert;

        public SubscriptionRenewalService(
            AppDbContext context,
            INotificationService notificationService,
            ISubscriptionService subscriptionService,
            IPromoCodeService promoCodeService,
            IAdminAlertService adminAlert)
        {
            _context = context;
            _notificationService = notificationService;
            _subscriptionService = subscriptionService;
            _promoCodeService = promoCodeService;
            _adminAlert = adminAlert;
        }

        public async Task<bool> HasPendingRequestAsync(int tenantId)
        {
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .AnyAsync(r => r.TenantId == tenantId
                    && r.RequestStatus == RenewalRequestStatus.Pending
                    && r.Status != DataStatus.Passive);
        }

        public async Task<int> CreateRequestAsync(int tenantId, RenewalRequestCreateDto dto, string? receiptFilePath)
        {
            // Duplicate talep kontrolü
            bool hasPending = await HasPendingRequestAsync(tenantId);
            if (hasPending)
                throw new InvalidOperationException("Zaten bekleyen bir abonelik talebiniz bulunmaktadır. Lütfen mevcut talebinizin sonuçlanmasını bekleyin.");

            // Yıllık abonelik seçeneği kaldırıldı
            if (dto.BillingPeriod == BillingPeriod.Annual)
                dto.BillingPeriod = BillingPeriod.Monthly;

            // Aktif aboneliği olan kullanıcılar yeni abonelik alamaz
            // Ancak abonelik bitiş tarihine 7 gün veya daha az kaldıysa yenileme talebine izin ver
            Tenant? existingTenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId);
            if (existingTenant != null && existingTenant.Plan != SubscriptionPlan.Trial)
            {
                bool isExpired = (existingTenant.SubscriptionEndDate ?? existingTenant.TrialEndDate) < TTDateTime.Now;
                if (!isExpired)
                {
                    var daysUntilExpiry = ((existingTenant.SubscriptionEndDate ?? existingTenant.TrialEndDate) - TTDateTime.Now).TotalDays;
                    if (daysUntilExpiry > 7)
                        throw new InvalidOperationException("Aktif aboneliğiniz devam ederken yeni bir abonelik talebi oluşturamazsınız. Abonelik bitiş tarihine 7 gün kala yenileme yapabilirsiniz.");
                }
            }

            SubscriptionRenewalRequest request = new SubscriptionRenewalRequest
            {
                TenantId = tenantId,
                SelectedPlan = dto.SelectedPlan,
                BillingPeriod = dto.BillingPeriod,
                ReceiptFilePath = receiptFilePath,
                RequestDate = TTDateTime.Now,
                RequestStatus = RenewalRequestStatus.Pending,
                Notes = dto.Notes,
                AppliedPromoCode = dto.PromoCode,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.SubscriptionRenewalRequests.Add(request);
            await _context.SaveChangesAsync();

            // Record promo code usage
            if (!string.IsNullOrWhiteSpace(dto.PromoCode))
            {
                await _promoCodeService.RecordUsageAsync(dto.PromoCode, tenantId);
            }

            // Notify super admin
            // Intentional: Tenant entity has no tenant query filter; need tenant name for notification
            Tenant? tenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId);
            ApplicationUser? superAdmin = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == null && u.Status != DataStatus.Passive);
            if (superAdmin != null)
            {
                await _notificationService.CreateNotificationAsync(new NotificationCreateDto
                {
                    Title = "Yeni Abonelik Talebi",
                    Message = $"{tenant?.CompanyName ?? "Bir kiracı"} '{dto.SelectedPlan}' planı için abonelik yenileme talebi gönderdi.",
                    Type = NotificationType.Info,
                    TargetType = NotificationTargetType.SpecificTenant,
                    TargetTenantId = null
                }, superAdmin.Id);
            }

            return request.Id;
        }

        public async Task<List<RenewalRequestReadDto>> GetRequestsByTenantAsync(int tenantId)
        {
            // Intentional: bypass tenant query filter — manually filtering by tenantId parameter
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => r.TenantId == tenantId && r.Status != DataStatus.Passive)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new RenewalRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    SelectedPlan = r.SelectedPlan,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    AppliedPromoCode = r.AppliedPromoCode,
                    CreatedDate = r.CreatedDate
                })
                .ToListAsync();
        }

        public async Task<RenewalRequestsDashboardDto> GetDashboardAsync()
        {
            DateTime now = TTDateTime.Now;
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            // Intentional: SuperAdmin-only operation — must see all renewal requests across tenants
            List<RenewalRequestReadDto> requests = await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => r.Status != DataStatus.Passive)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new RenewalRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    TenantCompanyName = r.Tenant.CompanyName,
                    TenantEmail = r.Tenant.Email,
                    SelectedPlan = r.SelectedPlan,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    AppliedPromoCode = r.AppliedPromoCode,
                    CreatedDate = r.CreatedDate
                })
                .ToListAsync();

            return new RenewalRequestsDashboardDto
            {
                PendingCount = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Pending),
                ApprovedThisMonth = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Approved && r.ApprovedDate.HasValue && r.ApprovedDate.Value >= thisMonthStart),
                RejectedThisMonth = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Rejected && r.CreatedDate >= thisMonthStart),
                Requests = requests
            };
        }

        public async Task<RenewalRequestReadDto?> GetRequestDetailsAsync(int requestId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            return await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .Where(r => r.Id == requestId && r.Status != DataStatus.Passive)
                .Select(r => new RenewalRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    TenantCompanyName = r.Tenant.CompanyName,
                    TenantEmail = r.Tenant.Email,
                    SelectedPlan = r.SelectedPlan,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    AppliedPromoCode = r.AppliedPromoCode,
                    CreatedDate = r.CreatedDate
                })
                .FirstOrDefaultAsync();
        }

        public async Task ApproveRequestAsync(int requestId, int approvedByUserId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            SubscriptionRenewalRequest? request = await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null) return;

            // Çifte onay koruması
            if (request.RequestStatus != RenewalRequestStatus.Pending) return;

            request.RequestStatus = RenewalRequestStatus.Approved;
            request.ApprovedDate = TTDateTime.Now;
            request.UpdatedDate = TTDateTime.Now;
            request.Status = DataStatus.Updated;

            // Determine the plan type from the selected plan string
            SubscriptionPlan planType = request.SelectedPlan switch
            {
                "Ekip" => SubscriptionPlan.Ekip,
                "Solo" => SubscriptionPlan.Solo,
                "Zincir" => SubscriptionPlan.Zincir,
                "Pro" => SubscriptionPlan.Ekip,            // Legacy
                "Basic" => SubscriptionPlan.Solo,           // Legacy
                "Enterprise" => SubscriptionPlan.Zincir,    // Legacy
                _ => SubscriptionPlan.Ekip
            };

            // Update tenant subscription dates
            // Intentional: Tenant entity has no tenant query filter; must update tenant subscription dates
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == request.TenantId);

            if (tenant != null)
            {
                // If tenant is on trial and trial hasn't expired yet, end the trial immediately
                if (tenant.Plan == SubscriptionPlan.Trial && tenant.TrialEndDate > TTDateTime.Now)
                {
                    tenant.TrialEndDate = TTDateTime.Now;
                }

                tenant.SubscriptionStartDate = TTDateTime.Now;
                tenant.BillingPeriod = request.BillingPeriod;

                // Duration based on billing period
                int months = request.BillingPeriod == BillingPeriod.Annual ? 12 : 1;

                // Preserve remaining days when renewing early
                DateTime baseDate = tenant.SubscriptionEndDate > TTDateTime.Now
                    ? tenant.SubscriptionEndDate.Value
                    : TTDateTime.Now;
                tenant.SubscriptionEndDate = baseDate.AddMonths(months);

                // New Ekip/Zincir subscribers get SMS included in their plan automatically
                // Only set SmsIncludedInPlan=true for NEW subscriptions (not already set)
                if ((planType == SubscriptionPlan.Ekip || planType == SubscriptionPlan.Zincir)
                    && !tenant.SmsIncludedInPlan
                    && !tenant.HasSmsPackage)
                {
                    tenant.SmsIncludedInPlan = true;
                    tenant.HasSmsPackage = true;
                }

                tenant.UpdatedDate = TTDateTime.Now;
                tenant.Status = DataStatus.Updated;
            }

            await _context.SaveChangesAsync();

            // Apply plan limits and feature flags from SubscriptionPlanDefinition
            await _subscriptionService.ApplyPlanLimitsToTenantAsync(request.TenantId, planType);

            // Notify tenant
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "Aboneliğiniz Yenilendi!",
                Message = $"'{request.SelectedPlan}' planı aboneliğiniz onaylanmıştır. Tüm özelliklerden yararlanmaya devam edebilirsiniz.",
                Type = NotificationType.Success,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = request.TenantId
            }, approvedByUserId);

            // Admin alert: subscription approved
            string tenantName = tenant?.CompanyName ?? $"TenantId={request.TenantId}";
            string tenantEmail = tenant?.Email ?? "";
            await _adminAlert.SendAlertAsync(
                "Abonelik Onaylandı",
                "Abonelik Talebi Onaylandı",
                $"Firma: {tenantName}\nE-posta: {tenantEmail}\nPlan: {request.SelectedPlan}\nDönem: {request.BillingPeriod}\nBitiş: {tenant?.SubscriptionEndDate:dd.MM.yyyy}");
        }

        public async Task RejectRequestAsync(int requestId, string reason, int rejectedByUserId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            SubscriptionRenewalRequest? request = await _context.SubscriptionRenewalRequests
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null) return;

            request.RequestStatus = RenewalRequestStatus.Rejected;
            request.RejectedReason = reason;
            request.UpdatedDate = TTDateTime.Now;
            request.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();

            // Notify tenant
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "Abonelik Talebiniz Reddedildi",
                Message = $"Abonelik yenileme talebiniz reddedildi. Sebep: {reason}",
                Type = NotificationType.Warning,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = request.TenantId
            }, rejectedByUserId);
        }
    }
}
