namespace TT.Application.Services
{
    public interface ISuperAdminAuditService
    {
        Task LogImpersonationAsync(int superAdminUserId, string superAdminEmail, int tenantId, string tenantName, string? ipAddress);
    }
}
