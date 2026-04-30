using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ITenantOwnerService
    {
        Task<List<TenantOwnerListDto>> GetAllAsync();
        Task<TenantOwnerDetailDto?> GetDetailAsync(int id);
        Task<int> CreateAsync(int userId, string fullName, string email, DateTime subscriptionStartDate, DateTime subscriptionEndDate);
        Task UpdateAsync(int id, string fullName, string email);
        Task DeactivateAsync(int id);
        Task ActivateAsync(int id);
        Task<List<TenantOwnerAssignableTenantDto>> GetUnassignedTenantsAsync();
        Task AssignTenantAsync(int tenantOwnerId, int tenantId);
        Task UnassignTenantAsync(int tenantOwnerId, int tenantId);
        Task DeleteAsync(int id);

        /// <summary>Patron kullanýcýsýnýn TenantId'sini null yapar (query filter bypass).</summary>
        Task ClearOwnerTenantAsync(int userId);

        /// <summary>Patron kullanýcýsýnýn TenantId'sini belirtilen þubeye set eder (query filter bypass).</summary>
        Task SetOwnerBranchAsync(int userId, int tenantId);
    }
}
