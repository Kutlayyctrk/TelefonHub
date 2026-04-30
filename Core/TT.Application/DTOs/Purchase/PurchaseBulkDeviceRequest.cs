using TT.Application.DTOs.Device;
using Microsoft.AspNetCore.Http;

namespace TT.Application.DTOs.Purchase
{
    public class PurchaseBulkDeviceRequest
    {
        public List<DeviceBulkItemRequest> Items { get; set; } = new();
        public string? Notes { get; set; }
        public bool IsDeferred { get; set; }
        public DateTime? DueDate { get; set; }
        public string Currency { get; set; } = "TL";
        public decimal? ExchangeRate { get; set; }
        
        // Customer Information (applied to the entire purchase)
        public int? CustomerId { get; set; }
        public bool IsNewCustomer { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerEmail { get; set; }
        public string? CustomerIdNumber { get; set; }
        public string? CustomerAddress { get; set; }
    }

    public class DeviceBulkItemRequest
    {
        public DeviceCreateDto DeviceDto { get; set; } = null!;
        public IFormFile? DevicePhoto1 { get; set; }
        public IFormFile? DevicePhoto2 { get; set; }
        public IFormFile? IdentityFrontPhoto { get; set; }
        public IFormFile? IdentityBackPhoto { get; set; }
    }
}
