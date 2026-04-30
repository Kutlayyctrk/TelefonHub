using System;

namespace TT.Domain.Enums
{
    [Flags]
    public enum TenantRole
    {
        None = 0,
        Yonetici = 1,
        Teknisyen = 2,
        Kasiyer = 4,
        SatisPersoneli = 8
    }
}
