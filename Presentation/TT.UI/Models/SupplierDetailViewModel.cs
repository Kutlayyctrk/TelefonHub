using TT.Application.DTOs.Supplier;
using TT.Domain.Entities;

namespace TT.UI.Models
{
    public class SupplierDetailViewModel
    {
        public SupplierReadDto Supplier { get; set; } = null!;
        public List<Purchase> Purchases { get; set; } = new();

        public int TotalPurchaseCount => Purchases.Count;

        // Toplam Alım Hacmi - iptal olup olmadığına bakmak gerekirse (Eğer Purchase iptali varsa) filtre eklenebilir. Projede şu an Purchase iptali yerine Delete var.
        public decimal TotalPurchaseVolume => Purchases.Sum(p => p.TotalAmount);

        // Ödenen Tutar (Nakit + Kart vb. ve Vadeli ise ödenmiş olanlar)
        // Eğer kredi kartı vs ise nakit/peşin sayılır (IsPaid = true ya da IsDeferred = false)
        public decimal TotalPaidAmount => Purchases.Where(p => !p.IsDeferred || p.IsPaid).Sum(p => p.TotalAmount);

        // Bekleyen/Vadeli Borç (Gecikmiş olanlar dahil)
        public decimal TotalDeferredDue => Purchases.Where(p => p.IsDeferred && !p.IsPaid).Sum(p => p.TotalAmount);
    }
}
