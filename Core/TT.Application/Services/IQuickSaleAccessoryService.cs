namespace TT.Application.Services
{
    public interface IQuickSaleAccessoryService
    {
        Task<List<QuickSaleSlotDto>> GetSlotsAsync(int tenantId);
        Task SaveSlotsAsync(int tenantId, List<SaveQuickSaleSlotDto> slots);
        Task<List<QuickSaleChipDto>> GetChipsForSalesPageAsync(int tenantId);
    }

    public class QuickSaleSlotDto
    {
        public int DisplayOrder { get; set; }
        public int? AccessoryId { get; set; }
        public string? AccessoryName { get; set; }
    }

    public class SaveQuickSaleSlotDto
    {
        public int DisplayOrder { get; set; }
        public int? AccessoryId { get; set; }
    }

    public class QuickSaleChipDto
    {
        public int AccessoryId { get; set; }
        public string Name { get; set; } = "";
        public decimal SalePrice { get; set; }
        public int StockQuantity { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public decimal PurchasePrice { get; set; }
        public int DisplayOrder { get; set; }
    }
}
