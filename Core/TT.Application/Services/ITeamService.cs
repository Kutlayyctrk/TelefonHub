using TT.Domain.Enums;

using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ITeamService
    {
        Task<TeamManageDto> GetTeamDataAsync(int tenantId);
        Task<AddStaffResultDto> AddStaffAsync(int tenantId, int createdByUserId, string fullName, string email, string password, TenantRole roles);
        Task<ChangeRoleResultDto> ChangeUserRoleAsync(int userId, TenantRole newRoles, int tenantId, int currentUserId);
        Task<ResetPasswordResultDto> ResetPasswordAsync(int userId, string newPassword, int tenantId, int currentUserId);
        Task<bool> RemoveUserFromTenantAsync(int userId, int tenantId, int currentUserId);
        Task<ToggleDirectSaleResultDto> ToggleDirectSaleAsync(int userId, int tenantId, int currentUserId);
    }
}
