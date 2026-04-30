using TT.Domain.Enums;

namespace TT.Application.DTOs.Sale
{
    // ------------------------------------------------------------------
    // Taslak sepet kalemi (JSON'a serialize edilir)
    // ------------------------------------------------------------------
    public class SaleDraftItemDto
    {
        public string ItemType { get; set; } = string.Empty; // "Device" | "Accessory"
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }
    }

    // ------------------------------------------------------------------
    // Yeni taslak oluþturma isteði (Satýþ Personeli ? API)
    // ------------------------------------------------------------------
    public class SaleDraftCreateDto
    {
        public string CustomerName { get; set; } = string.Empty;
        public List<SaleDraftItemDto> Items { get; set; } = [];
    }

    // ------------------------------------------------------------------
    // Taslak listeleme / yükleme sonucu (Kasiyer için)
    // ------------------------------------------------------------------
    public class SaleDraftReadDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public decimal EstimatedTotal { get; set; }
        public SaleDraftStatus DraftStatus { get; set; }
        public string CreatedByUserName { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public List<SaleDraftItemDto> Items { get; set; } = [];
    }

    // ------------------------------------------------------------------
    // Barkod aramasý sonucu (Satýþ Personeli ? kamera tarayýcý)
    // ------------------------------------------------------------------
    public class BarcodeProductDto
    {
        public bool Found { get; set; }
        public string ItemType { get; set; } = string.Empty; // "Device" | "Accessory"
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string? Category { get; set; }
        public decimal SalePrice { get; set; }
        public int StockQuantity { get; set; }
        public string? BarcodeNumber { get; set; }
    }
}
