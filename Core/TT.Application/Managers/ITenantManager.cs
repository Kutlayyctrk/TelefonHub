using TT.Application.DTOs.Tenant;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface ITenantManager : IManager<Tenant, TenantCreateDto, TenantUpdateDto, TenantDeleteDto, TenantReadDto>
    {
        Task SetOwnerUserIdAsync(int tenantId, int userId);
    }
}
