using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TT.Domain.Enums
{
    public enum RepairStatus
    {
        Pending = 0, //Beklemede
        BeingRepaired=2, //Tamir Ediliyor
        Repaired=3, //Tamir Edildi
        Delivered= 4, //Teslim Edildi
        Cancelled = 5 //İptal Edildi
    }
}
