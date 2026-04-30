namespace TT.Domain.Constants
{

    /// <summary>
    /// Uygulama genelinde kullanýlan rol tanýmlarý (SuperAdmin, Admin) ve yetkilendirme policy sabitleri.
    /// </summary>
    public static class RoleConstants
    {
        public const string SuperAdmin = "SuperAdmin";
        public const string Admin = "Admin";

        public const string SuperAdminPolicy = "SuperAdminOnly";
    }
}
