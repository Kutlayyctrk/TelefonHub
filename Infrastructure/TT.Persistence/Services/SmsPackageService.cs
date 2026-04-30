using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Notification;
using TT.Application.DTOs.SmsPackage;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class SmsPackageService : ISmsPackageService
    {
        private readonly AppDbContext _context;
        private readonly INotificationService _notificationService;

        public SmsPackageService(
            AppDbContext context,
            INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<bool> HasPendingRequestAsync(int tenantId)
        {
            return await _context.SmsPackageRequests
                .IgnoreQueryFilters()
                .AnyAsync(r => r.TenantId == tenantId
                    && r.RequestStatus == RenewalRequestStatus.Pending
                    && r.Status != DataStatus.Passive);
        }

        public async Task<bool> HasActiveSmsPackageAsync(int tenantId)
        {
            // Intentional: Tenant entity has no tenant query filter
            Tenant? tenant = await _context.Tenants
                .AsNoTracking()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant == null) return false;

            return tenant.HasSmsPackage
                && tenant.SmsPackageEndDate.HasValue
                && tenant.SmsPackageEndDate.Value > TTDateTime.Now;
        }

        public async Task<int> CreateRequestAsync(int tenantId, SmsPackageRequestCreateDto dto, string? receiptFilePath)
        {
            // Duplicate talep kontrolü
            bool hasPending = await HasPendingRequestAsync(tenantId);
            if (hasPending)
                throw new InvalidOperationException("Zaten bekleyen bir SMS paketi talebiniz bulunmaktadýr. Lütfen mevcut talebinizin sonuçlanmasýný bekleyin.");

            SmsPackageRequest request = new SmsPackageRequest
            {
                TenantId = tenantId,
                BillingPeriod = dto.BillingPeriod,
                ReceiptFilePath = receiptFilePath,
                RequestDate = TTDateTime.Now,
                RequestStatus = RenewalRequestStatus.Pending,
                Notes = dto.Notes,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.SmsPackageRequests.Add(request);
            await _context.SaveChangesAsync();

            // Notify super admin
            Tenant? tenant = await _context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId);
            ApplicationUser? superAdmin = await _context.Users.FirstOrDefaultAsync(u => u.TenantId == null && u.Status != DataStatus.Passive);
            if (superAdmin != null)
            {
                await _notificationService.CreateNotificationAsync(new NotificationCreateDto
                {
                    Title = "Yeni SMS Paketi Talebi",
                    Message = $"{tenant?.CompanyName ?? "Bir kiracý"} SMS paketi abonelik talebi gönderdi.",
                    Type = NotificationType.Info,
                    TargetType = NotificationTargetType.SpecificTenant,
                    TargetTenantId = null
                }, superAdmin.Id);
            }

            return request.Id;
        }

        public async Task<List<SmsPackageRequestReadDto>> GetRequestsByTenantAsync(int tenantId)
        {
            // Intentional: bypass tenant query filter — manually filtering by tenantId parameter
            return await _context.SmsPackageRequests
                .IgnoreQueryFilters()
                .Where(r => r.TenantId == tenantId && r.Status != DataStatus.Passive)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new SmsPackageRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    CreatedDate = r.CreatedDate
                })
                .ToListAsync();
        }

        public async Task<SmsPackageRequestsDashboardDto> GetDashboardAsync()
        {
            DateTime now = TTDateTime.Now;
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            // Intentional: SuperAdmin-only operation — must see all SMS package requests across tenants
            List<SmsPackageRequestReadDto> requests = await _context.SmsPackageRequests
                .IgnoreQueryFilters()
                .Where(r => r.Status != DataStatus.Passive)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new SmsPackageRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    TenantCompanyName = r.Tenant.CompanyName,
                    TenantEmail = r.Tenant.Email,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    CreatedDate = r.CreatedDate
                })
                .ToListAsync();

            return new SmsPackageRequestsDashboardDto
            {
                PendingCount = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Pending),
                ApprovedThisMonth = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Approved && r.ApprovedDate.HasValue && r.ApprovedDate.Value >= thisMonthStart),
                RejectedThisMonth = requests.Count(r => r.RequestStatus == RenewalRequestStatus.Rejected && r.CreatedDate >= thisMonthStart),
                Requests = requests
            };
        }

        public async Task<SmsPackageRequestReadDto?> GetRequestDetailsAsync(int requestId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            return await _context.SmsPackageRequests
                .IgnoreQueryFilters()
                .Where(r => r.Id == requestId && r.Status != DataStatus.Passive)
                .Select(r => new SmsPackageRequestReadDto
                {
                    Id = r.Id,
                    TenantId = r.TenantId,
                    TenantCompanyName = r.Tenant.CompanyName,
                    TenantEmail = r.Tenant.Email,
                    BillingPeriod = r.BillingPeriod,
                    ReceiptFilePath = r.ReceiptFilePath,
                    RequestDate = r.RequestDate,
                    RequestStatus = r.RequestStatus,
                    ApprovedDate = r.ApprovedDate,
                    RejectedDate = r.UpdatedDate,
                    RejectedReason = r.RejectedReason,
                    Notes = r.Notes,
                    CreatedDate = r.CreatedDate
                })
                .FirstOrDefaultAsync();
        }

        public async Task ApproveRequestAsync(int requestId, int approvedByUserId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            SmsPackageRequest? request = await _context.SmsPackageRequests
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null) return;

            // Çifte onay korumasý
            if (request.RequestStatus != RenewalRequestStatus.Pending) return;

            request.RequestStatus = RenewalRequestStatus.Approved;
            request.ApprovedDate = TTDateTime.Now;
            request.UpdatedDate = TTDateTime.Now;
            request.Status = DataStatus.Updated;

            // Update tenant SMS package
            // Intentional: Tenant entity has no tenant query filter
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == request.TenantId);

            if (tenant != null)
            {
                tenant.HasSmsPackage = true;
                tenant.SmsPackageStartDate = TTDateTime.Now;

                // Duration based on billing period
                int months = request.BillingPeriod == BillingPeriod.Annual ? 12 : 1;

                // Preserve remaining days when renewing early
                DateTime baseDate = tenant.SmsPackageEndDate.HasValue && tenant.SmsPackageEndDate.Value > TTDateTime.Now
                    ? tenant.SmsPackageEndDate.Value
                    : TTDateTime.Now;
                tenant.SmsPackageEndDate = baseDate.AddMonths(months);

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

                tenant.UpdatedDate = TTDateTime.Now;
                tenant.Status = DataStatus.Updated;
            }

            await _context.SaveChangesAsync();

            // Notify tenant
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "SMS Paketiniz Aktif!",
                Message = "SMS paketi aboneliðiniz onaylanmýþtýr. Tamir tamamlanan iþlemlerinizde müþterilerinize otomatik SMS gönderilecektir.",
                Type = NotificationType.Success,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = request.TenantId
            }, approvedByUserId);
        }

        public async Task RejectRequestAsync(int requestId, string reason, int rejectedByUserId)
        {
            // Intentional: SuperAdmin-only operation — must access any request by ID
            SmsPackageRequest? request = await _context.SmsPackageRequests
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
                Title = "SMS Paketi Talebiniz Reddedildi",
                Message = $"SMS paketi abonelik talebiniz reddedildi. Sebep: {reason}",
                Type = NotificationType.Warning,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = request.TenantId
            }, rejectedByUserId);
        }

        public async Task RevokeSmsPackageAsync(int tenantId, int revokedByUserId)
        {
            // Intentional: Tenant entity has no tenant query filter
            Tenant? tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant == null) return;

            tenant.HasSmsPackage = false;
            tenant.SmsPackageStartDate = null;
            tenant.SmsPackageEndDate = null;
            tenant.SmsIncludedInPlan = false;
            tenant.MaxSMS = null;
            tenant.SmsPerBranch = null;
            tenant.CurrentSMSThisMonth = 0;
            tenant.UpdatedDate = TTDateTime.Now;
            tenant.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();

            // Notify tenant
            await _notificationService.CreateNotificationAsync(new NotificationCreateDto
            {
                Title = "SMS Paketiniz \u0130ptal Edildi",
                Message = "SMS paketi aboneli\u011finiz y\u00f6netici taraf\u0131ndan iptal edilmi\u015ftir. Yeniden SMS \u00f6zelli\u011finden yararlanmak i\u00e7in SMS paketi sat\u0131n alabilirsiniz.",
                Type = NotificationType.Warning,
                TargetType = NotificationTargetType.SpecificTenant,
                TargetTenantId = tenantId
            }, revokedByUserId);
        }
    }
}
