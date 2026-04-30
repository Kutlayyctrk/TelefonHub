using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ISubscriptionService
    {
        Task<bool> HasActiveSubscriptionAsync(int tenantId);
        Task<SubscriptionInfoDto?> GetSubscriptionInfoAsync(int tenantId);
        Task ApplyPlanLimitsToTenantAsync(int tenantId, SubscriptionPlan plan);
        Task<SubscriptionPlanDefinition?> GetPlanDefinitionAsync(SubscriptionPlan planType);
        Task<TenantPaymentInfoDto?> GetTenantPaymentInfoAsync(int tenantId);
        Task SavePaymentTokenAsync(int tenantId, string token, int planDefinitionId);
        Task<TenantPaymentCallbackResult> ProcessPaymentCallbackAsync(string token, IIyzicoSubscriptionService iyzicoService);
        Task<bool> ProcessWebhookOrderAsync(string subscriptionReferenceCode, string orderStatus);
        Task<(bool Success, string? ErrorMessage)> CancelSubscriptionAsync(int tenantId, IIyzicoSubscriptionService iyzicoService);
        Task UpdateTenantPaymentIdentityAsync(int tenantId, string? ownerSurname, string? identityNumber);

        // SMS Package (iyzico)
        Task SaveSmsPaymentTokenAsync(int tenantId, string token);
        Task<TenantPaymentCallbackResult> ProcessSmsPaymentCallbackAsync(string token, IIyzicoSubscriptionService iyzicoService);
        Task<(bool Success, string? ErrorMessage)> CancelSmsSubscriptionAsync(int tenantId, IIyzicoSubscriptionService iyzicoService);
    }
}
