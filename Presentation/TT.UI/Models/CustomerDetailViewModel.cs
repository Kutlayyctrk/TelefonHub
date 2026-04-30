using TT.Application.DTOs.Customer;
using TT.Application.DTOs.Sale;
using TT.Application.DTOs.Repair;
using TT.Domain.Entities;

namespace TT.UI.Models
{
    public class CustomerDetailViewModel
    {
        public CustomerReadDto Customer { get; set; } = null!;
        public List<Sale> Sales { get; set; } = new();
        public List<Repair> Repairs { get; set; } = new();
        
        public int TotalSalesCount => Sales.Count;
        public int TotalRepairsCount => Repairs.Count;
        
        // Ciro, KDV ve Komisyon indirilmiş SubTotal (veya GrandTotal) üzerinden hesaplanır
        public decimal TotalSalesVolume => Sales.Where(s => !s.IsCancelled).Sum(s => s.GrandTotal);
        public decimal TotalRepairsVolume => Repairs.Where(r => r.RepairStatus == TT.Domain.Enums.RepairStatus.Delivered || r.RepairStatus == TT.Domain.Enums.RepairStatus.Repaired).Sum(r => r.RepairPrice);
        public decimal TotalVolume => TotalSalesVolume + TotalRepairsVolume;
    }
}
