using TT.Application.DTOs.Device;

namespace TT.Application.DTOs.Purchase
{
    public class PurchaseDeviceRequest
    {
        public DeviceCreateDto DeviceDto { get; set; } = null!;
        public string? Notes { get; set; }
        public decimal PurchasePrice { get; set; }
        public bool IsDeferred { get; set; }
        public DateTime? DueDate { get; set; }
        public string Currency { get; set; } = "TL";
        public decimal? ExchangeRate { get; set; }
        public decimal? SalePrice { get; set; }

        // Optional Customer Information
        public int? CustomerId { get; set; }
        public bool IsNewCustomer { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerIdNumber { get; set; }
    }
}
