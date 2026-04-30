using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TT.Application.Managers;
using TT.Application.Services;
using TT.InnerInfrastructure.Managers;
using TT.InnerInfrastructure.Services;

namespace TT.InnerInfrastructure.DependencyResolvers
{
    public static class ManagerServiceInjection
    {
        public static void AddManagerServices(this IServiceCollection services, IConfiguration? configuration = null)
        {
            services.AddSingleton<IDevicePasswordEncryptor, DevicePasswordEncryptor>();
            services.AddScoped<ITenantManager, TenantManager>();
            services.AddScoped<ICustomerManager, CustomerManager>();
            services.AddScoped<IPartManager, PartManager>();
            services.AddScoped<IPartCategoryManager, PartCategoryManager>();
            services.AddScoped<IRepairManager, RepairManager>();
            services.AddScoped<IRepairItemManager, RepairItemManager>();
            services.AddScoped<IDeviceBrandManager, DeviceBrandManager>();
            services.AddScoped<IDeviceModelManager, DeviceModelManager>();
            services.AddScoped<IDeviceManager, DeviceManager>();
            services.AddScoped<IApplicationUserManager, ApplicationUserManager>();
            services.AddScoped<IApplicationRoleManager, ApplicationRoleManager>();
            services.AddScoped<IAccessoryManager, AccessoryManager>();
            services.AddScoped<IAccessoryCategoryManager, AccessoryCategoryManager>();
            services.AddScoped<ISupplierManager, SupplierManager>();
            services.AddScoped<IExpenseManager, ExpenseManager>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<ISaleService, SaleService>();
            services.AddScoped<IRepairService, RepairService>();
            services.AddScoped<IPurchaseService, PurchaseService>();
            services.AddScoped<IBarcodeService, BarcodeService>();
            services.AddScoped<ILabelService, LabelService>();
            services.AddScoped<IDeviceCatalogPdfService, DeviceCatalogPdfService>();
            services.AddScoped<IDailyCloseReportService, DailyCloseReportService>();
            services.AddScoped<IEmailService, SmtpEmailService>();
            services.AddScoped<IAdminAlertService, AdminAlertService>();
            services.AddScoped<ICancellationService, CancellationService>();
            services.AddScoped<ITodoItemManager, TodoItemManager>();
            services.AddScoped<IImageService, ImageService>();

            // SMS Service
            if (configuration != null)
            {
                services.Configure<SmsSettings>(configuration.GetSection("SmsSettings"));
            }
            services.AddHttpClient<ISmsService, NetgsmSmsService>();
        }
    }
}
