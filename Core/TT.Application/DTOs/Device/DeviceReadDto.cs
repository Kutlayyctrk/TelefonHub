using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Device
{
    public class DeviceReadDto : BaseDto
    {
        public int Id { get; set; }
        public int? BrandId { get; set; }
        public string? BrandName { get; set; }
        public int? ModelId { get; set; }
        public string? ModelName { get; set; }
        public string? IMEI { get; set; }
        public string? Condition { get; set; }
        public string? Category { get; set; }
        public string? CustomModelName { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal AdditionalCost { get; set; }
        public decimal TotalCost => PurchasePrice + AdditionalCost;
        public decimal Profit => SalePrice - TotalCost;
        public bool IsSold { get; set; }
        public bool IsSecondHand { get; set; }
        public DateTime? SoldDate { get; set; }
        public string? BuyerName { get; set; }
        public string? BuyerPhone { get; set; }
        public int? SellerId { get; set; }
        public string? SellerName { get; set; }
        public string? SellerPhone { get; set; }
        public string? SellerIdNumber { get; set; }
        public string? SellerAddress { get; set; }
        public string? IdentityFrontPhotoUrl { get; set; }
        public string? IdentityBackPhotoUrl { get; set; }
        public bool HasInvoice { get; set; }
        public string? Storage { get; set; }
        public int? BatteryPercentage { get; set; }
        public bool HasBox { get; set; }
        public string? DevicePhoto1Url { get; set; }
        public string? DevicePhoto2Url { get; set; }
        public string? BarcodeNumber { get; set; }
        public string? PaymentType { get; set; }
        public decimal? VatPercent { get; set; }
        public decimal? CommissionPercent { get; set; }
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool HasWarranty { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public string? Color { get; set; }
        public string? Origin { get; set; }
        public string? Notes { get; set; }
    }
}
