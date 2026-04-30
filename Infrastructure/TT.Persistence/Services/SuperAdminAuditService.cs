using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class SuperAdminAuditService : ISuperAdminAuditService
    {
        private readonly AppDbContext _dbContext;

        public SuperAdminAuditService(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task LogImpersonationAsync(int superAdminUserId, string superAdminEmail, int tenantId, string tenantName, string? ipAddress)
        {
            _dbContext.SuperAdminAuditLogs.Add(new SuperAdminAuditLog
            {
                SuperAdminUserId = superAdminUserId,
                SuperAdminEmail = superAdminEmail,
                TenantId = tenantId,
                TenantName = tenantName,
                Action = "ImpersonateTenant",
                IpAddress = ipAddress,
                CreatedDate = TTDateTime.Now
            });
            await _dbContext.SaveChangesAsync();
        }
    }
}
