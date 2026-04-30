namespace TT.Application.DTOs.Sale
{
    public class SaleEditDto
    {
        public int SaleId { get; set; }
        public string PaymentType { get; set; } = "Nakit";
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public List<SaleEditItemDto> Items { get; set; } = [];
        public List<int> RemovedSaleItemIds { get; set; } = [];
        public List<SaleEditNewDeviceDto> NewDevices { get; set; } = [];
        public List<SaleEditNewAccessoryDto> NewAccessories { get; set; } = [];
    }

    public class SaleEditItemDto
    {
        public int SaleItemId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public class SaleEditNewDeviceDto
    {
        public int DeviceId { get; set; }
        public decimal SalePrice { get; set; }
    }

    public class SaleEditNewAccessoryDto
    {
        public int AccessoryId { get; set; }
        public int Quantity { get; set; }
        public decimal SalePrice { get; set; }
    }
}
