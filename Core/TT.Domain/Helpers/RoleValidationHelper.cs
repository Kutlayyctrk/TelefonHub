using TT.Domain.Enums;

namespace TT.Domain.Helpers
{
    public static class RoleValidationHelper
    {
        private static readonly TenantRole ExclusiveRoles = TenantRole.Yonetici | TenantRole.SatisPersoneli;
        private static readonly TenantRole CompatibleRoles = TenantRole.Kasiyer | TenantRole.Teknisyen;

        public static bool IsValid(TenantRole roles, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (roles == TenantRole.None)
            {
                errorMessage = "En az bir rol seçilmelidir.";
                return false;
            }

            bool hasYonetici = roles.HasFlag(TenantRole.Yonetici);
            bool hasSatisPersoneli = roles.HasFlag(TenantRole.SatisPersoneli);
            bool hasKasiyer = roles.HasFlag(TenantRole.Kasiyer);
            bool hasTeknisyen = roles.HasFlag(TenantRole.Teknisyen);

            bool hasAnyExclusive = hasYonetici || hasSatisPersoneli;
            bool hasAnyCompatible = hasKasiyer || hasTeknisyen;

            // Two exclusive roles together
            if (hasYonetici && hasSatisPersoneli)
            {
                errorMessage = "Yönetici ve Satýþ Personeli rolleri ayný anda atanamaz. Bu roller tek baþýna kullanýlmalýdýr.";
                return false;
            }

            // Exclusive + compatible combination
            if (hasAnyExclusive && hasAnyCompatible)
            {
                string exclusiveRole = hasYonetici ? "Yönetici" : "Satýþ Personeli";

                var compatibleNames = new List<string>();
                if (hasKasiyer) compatibleNames.Add("Kasiyer");
                if (hasTeknisyen) compatibleNames.Add("Teknisyen");
                string compatibleList = string.Join(" ve ", compatibleNames);

                errorMessage = $"{exclusiveRole} rolü tek baþýna atanmalýdýr; {compatibleList} rolü ile birleþtirilemez. " +
                               $"Lütfen ya yalnýzca '{exclusiveRole}' ya da yalnýzca {compatibleList} rolünü seçiniz.";
                return false;
            }

            return true;
        }
    }
}
