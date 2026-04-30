using Microsoft.AspNetCore.Mvc.Rendering;
using TT.Domain.Enums;

namespace TT.UI.Helpers
{
    public static class EnumDisplayExtensions
    {
        private static readonly Dictionary<RepairStatus, string> RepairStatusNames = new()
        {
            { RepairStatus.Pending, "Beklemede" },
            { RepairStatus.BeingRepaired, "Tamir Ediliyor" },
            { RepairStatus.Repaired, "Tamir Edildi" },
            { RepairStatus.Delivered, "Teslim Edildi" },
            { RepairStatus.Cancelled, "İptal Edildi" }
        };

        private static readonly Dictionary<PaymentStatus, string> PaymentStatusNames = new()
        {
            { PaymentStatus.Unpaid, "Ödenmedi" },
            { PaymentStatus.PaidCash, "Nakit Ödendi" },
            { PaymentStatus.PaidCard, "Kart ile Ödendi" },
            { PaymentStatus.PaidTransfer, "Havale ile Ödendi" }
        };

        private static readonly Dictionary<SupplierType, string> SupplierTypeNames = new()
        {
            { SupplierType.Aksesuar, "Aksesuar" },
            { SupplierType.YedekParca, "Yedek Parça" },
            { SupplierType.Both, "Her İkisi" }
        };

        private static readonly Dictionary<ExpenseCategory, string> ExpenseCategoryNames = new()
        {
            { ExpenseCategory.Rent, "Kira" },
            { ExpenseCategory.Electricity, "Elektrik" },
            { ExpenseCategory.Water, "Su" },
            { ExpenseCategory.Internet, "İnternet" },
            { ExpenseCategory.Accountant, "Muhasebeci" },
            { ExpenseCategory.EmployeeSalary, "Çalışan Maaşı" },
            { ExpenseCategory.OfficeSupplies, "Ofis Malzemeleri" },
            { ExpenseCategory.Other, "Diğer" },
            { ExpenseCategory.Zayi, "Zayi/Fire" }
        };

        private static readonly Dictionary<ExpensePeriod, string> ExpensePeriodNames = new()
        {
            { ExpensePeriod.Daily, "Günlük" },
            { ExpensePeriod.Weekly, "Haftalık" },
            { ExpensePeriod.Monthly, "Aylık" },
            { ExpensePeriod.OneTime, "Tek Seferlik" }
        };

        private static readonly Dictionary<TenantRole, string> TenantRoleNames = new()
        {
            { TenantRole.Yonetici, "Yönetici" },
            { TenantRole.Teknisyen, "Teknisyen" },
            { TenantRole.Kasiyer, "Kasiyer" },
            { TenantRole.SatisPersoneli, "Satış Personeli" }
        };

        private static readonly Dictionary<RepairType, string> RepairTypeNames = new()
        {
            { RepairType.Onarim, "Onarım" },
            { RepairType.Yazilimsal, "Yazılımsal" },
            { RepairType.ParcaDegisimi, "Parça Değişimi" }
        };

        private static readonly Dictionary<WasteStatus, string> WasteStatusNames = new()
        {
            { WasteStatus.PendingApproval, "Onay Bekliyor" },
            { WasteStatus.Approved, "Onaylandı" },
            { WasteStatus.Rejected, "Reddedildi" }
        };

        public static string ToDisplayString(this RepairStatus status)
        {
            return RepairStatusNames.TryGetValue(status, out var name) ? name : status.ToString();
        }

        public static string ToDisplayString(this PaymentStatus status)
        {
            return PaymentStatusNames.TryGetValue(status, out var name) ? name : status.ToString();
        }

        public static string ToDisplayString(this SupplierType status)
        {
            return SupplierTypeNames.TryGetValue(status, out var name) ? name : status.ToString();
        }

        public static string ToDisplayString(this ExpenseCategory category)
        {
            return ExpenseCategoryNames.TryGetValue(category, out var name) ? name : category.ToString();
        }

        public static string ToDisplayString(this ExpensePeriod period)
        {
            return ExpensePeriodNames.TryGetValue(period, out var name) ? name : period.ToString();
        }

        public static string ToDisplayString(this RepairType type)
        {
            return RepairTypeNames.TryGetValue(type, out var name) ? name : type.ToString();
        }

        public static string ToDisplayString(this WasteStatus status)
        {
            return WasteStatusNames.TryGetValue(status, out var name) ? name : status.ToString();
        }

        public static string ToDisplayString(this TenantRole role)
        {
            if (role == TenantRole.None)
                return "Rol Yok";

            var names = new List<string>();
            foreach (var kvp in TenantRoleNames)
            {
                if (role.HasFlag(kvp.Key))
                    names.Add(kvp.Value);
            }
            return names.Count > 0 ? string.Join(", ", names) : role.ToString();
        }

        public static IEnumerable<(TenantRole Flag, string DisplayName, string BadgeClass)> GetIndividualRoles(this TenantRole role)
        {
            foreach (var kvp in TenantRoleNames)
            {
                if (role.HasFlag(kvp.Key))
                    yield return (kvp.Key, kvp.Value, kvp.Key.TenantRoleBadgeClass());
            }
        }

        public static string TenantRoleBadgeClass(this TenantRole role) => role switch
        {
            TenantRole.Yonetici => "bg-primary",
            TenantRole.Teknisyen => "bg-success",
            TenantRole.Kasiyer => "bg-warning text-dark",
            TenantRole.SatisPersoneli => "bg-purple",
            _ => "bg-secondary"
        };

        public static List<SelectListItem> ToSelectList<TEnum>() where TEnum : struct, Enum
        {
            return Enum.GetValues<TEnum>()
                .Select(e => new SelectListItem
                {
                    Value = Convert.ToInt32(e).ToString(),
                    Text = e switch
                    {
                        RepairStatus rs => rs.ToDisplayString(),
                        PaymentStatus ps => ps.ToDisplayString(),
                        SupplierType st => st.ToDisplayString(),
                        ExpenseCategory ec => ec.ToDisplayString(),
                        ExpensePeriod ep => ep.ToDisplayString(),
                        TenantRole tr => tr.ToDisplayString(),
                        RepairType rt => rt.ToDisplayString(),
                        _ => e.ToString()
                    }
                })
                .ToList();
        }
    }
}
