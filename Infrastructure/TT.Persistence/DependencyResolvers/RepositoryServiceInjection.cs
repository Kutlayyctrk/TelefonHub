using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Persistence.Repositories;
using TT.Persistence.Services;


namespace TT.Persistence.DependencyResolvers
{
    public static class RepositoryServiceInjection
    {
        public static void AddRepositoryServices(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ITenantResolver, HttpTenantResolver>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<ITenantRepository, TenantRepository>();
            services.AddScoped<ICustomerRepository, CustomerRepository>();
            services.AddScoped<IPartRepository, PartRepository>();
            services.AddScoped<IPartCategoryRepository, PartCategoryRepository>();
            services.AddScoped<IRepairRepository, RepairRepository>();
            services.AddScoped<IRepairItemRepository, RepairItemRepository>();
            services.AddScoped<IDeviceBrandRepository, DeviceBrandRepository>();
            services.AddScoped<IDeviceModelRepository, DeviceModelRepository>();
            services.AddScoped<IDeviceRepository, DeviceRepository>();
            services.AddScoped<IApplicationUserRepository, ApplicationUserRepository>();
            services.AddScoped<IApplicationRoleRepository, ApplicationRoleRepository>();
            services.AddScoped<IAccessoryRepository, AccessoryRepository>();
            services.AddScoped<IAccessoryCategoryRepository, AccessoryCategoryRepository>();
            services.AddScoped<ISupplierRepository, SupplierRepository>();
            services.AddScoped<IExpenseRepository, ExpenseRepository>();
            services.AddScoped<IPurchaseRepository, PurchaseRepository>();
            services.AddScoped<ISaleRepository, SaleRepository>();
            services.AddScoped<IBarcodeSequenceRepository, BarcodeSequenceRepository>();
            services.AddScoped<IPromoCodeRepository, PromoCodeRepository>();
            services.AddScoped<ISuperAdminRepository, SuperAdminRepository>();
            services.AddScoped<ITenantSeedService, TenantSeedService>();
            services.AddScoped<ISuperAdminService, SuperAdminService>();
            services.AddScoped<ISuperAdminAuditService, SuperAdminAuditService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<ISubscriptionRenewalService, SubscriptionRenewalService>();
            services.AddScoped<ISmsPackageService, SmsPackageService>();
            services.AddScoped<ISubscriptionService, SubscriptionService>();
            services.AddScoped<IFeatureAccessService, FeatureAccessService>();
            services.AddScoped<ITeamService, TeamService>();
            services.AddScoped<IPublicProductService, PublicProductService>();
            services.AddScoped<IPublicRepairTrackingService, PublicRepairTrackingService>();
            services.AddScoped<IFeedbackService, FeedbackService>();
            services.AddScoped<IPromoCodeService, PromoCodeService>();
            services.AddScoped<ISqlDistributedLockManager, SqlDistributedLockManager>();
            services.AddScoped<IDatabaseMigrationService, DatabaseMigrationService>();
            services.AddScoped<IStaffNumberService, StaffNumberService>();
            services.AddScoped<ITargetService, TargetService>();
            services.AddScoped<IQuickSaleAccessoryService, QuickSaleAccessoryService>();
            services.AddScoped<IWasteRepository, WasteRepository>();
            services.AddScoped<IWasteService, WasteService>();
            services.AddScoped<ISaleDraftService, SaleDraftService>();
            services.AddScoped<IOwnerDashboardService, OwnerDashboardService>();
            services.AddScoped<ITenantOwnerService, TenantOwnerService>();
            services.AddScoped<IMarketListingRepository, MarketListingRepository>();
            services.AddScoped<IMarketService, MarketService>();
            services.AddScoped<ISupportChatService, SupportChatService>();
            services.AddScoped<ITodoItemRepository, TodoItemRepository>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IPushNotificationService, PushNotificationService>();
            services.AddScoped<IAutoNotificationService, AutoNotificationService>();
            services.AddHostedService<RecurringExpenseGeneratorService>();
            services.AddHostedService<MarketListingCleanupService>();
            services.AddHostedService<ScheduledNotificationService>();
            services.AddHostedService<DeferredPaymentReminderService>();
        }
    }
}
