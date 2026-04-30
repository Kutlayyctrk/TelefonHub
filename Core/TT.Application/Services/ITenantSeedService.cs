namespace TT.Application.Services
{
    public interface ITenantSeedService
    {
        Task SeedDataForTenantAsync(int tenantId);
    } 
}
