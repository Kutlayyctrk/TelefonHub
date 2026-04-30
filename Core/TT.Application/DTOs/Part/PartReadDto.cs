using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Part
{
    public class PartReadDto : BaseDto
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Name { get; set; }
        public int StockQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public int MinStockLevel { get; set; }
        public string? BarcodeNumber { get; set; }
        public bool TrackStock => MinStockLevel >= 0;
        public bool IsLowStock => MinStockLevel > 0 && StockQuantity <= MinStockLevel;
        public DateTime CreatedDate { get; set; }
    }
}
