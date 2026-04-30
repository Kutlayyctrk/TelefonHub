namespace TT.Domain.Constants
{

    /// <summary>
    /// JWT token içinde taþýnan multi-tenant kimlik bilgileri (TenantId, rol, þirket adý) ve SuperAdmin taklit modu (impersonation) claim anahtarlarý.
    /// </summary>
    public static class ClaimConstants
    {
        public const string TenantId = "TenantId";
        public const string TenantRole = "TenantRole";
        public const string CompanyName = "CompanyName";

        // TenantOwner (Multi-Branch Owner)
        public const string TenantOwnerId = "TenantOwnerId";

        // Profit Visibility
        public const string CanViewProfit = "CanViewProfit";

        // SuperAdmin impersonation
        public const string ImpersonatedTenantId = "ImpersonatedTenantId";
        public const string ImpersonatedCompanyName = "ImpersonatedCompanyName";
        public const string IsImpersonating = "IsImpersonating";
    }
}
