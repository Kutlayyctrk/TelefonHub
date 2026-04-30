namespace TT.Application.DTOs.Sale
{
    public class CartSaleRequestDto
    {
        public int? CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public bool IsYonetici { get; set; }
        public string? PaymentType { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public int? StaffId { get; set; }
        public List<CartDeviceItemDto> Devices { get; set; } = [];
        public List<CartAccessoryItemDto> Accessories { get; set; } = [];
    }
}
