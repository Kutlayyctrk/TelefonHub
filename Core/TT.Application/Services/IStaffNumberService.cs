namespace TT.Application.Services
{
    public interface IStaffNumberService
    {
        /// <summary>
        /// Generates and persists a unique StaffNumber for the given staff member within the tenant.
        /// Format: "XXXX-YYY" where XXXX = tenant code (4 digits from TenantId), YYY = sequential per tenant.
        /// </summary>
        Task<string> GenerateStaffNumberAsync(int tenantId, int staffId);
    }
}
