namespace TT.Application.DTOs.Purchase
{
    public class PurchaseDeviceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int? PurchaseId { get; set; }
        public List<int> DeviceIds { get; set; } = new();
    }
}
