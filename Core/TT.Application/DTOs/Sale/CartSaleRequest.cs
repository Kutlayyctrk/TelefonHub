namespace TT.Application.DTOs.Sale
{
    public class CartSaleRequest
    {
        public int? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? PaymentType { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public int? StaffId { get; set; }
        public List<CartDeviceItem> Devices { get; set; } = [];
        public List<CartAccessoryItem> Accessories { get; set; } = [];
    }
}
