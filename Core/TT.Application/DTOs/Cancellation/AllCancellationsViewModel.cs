using TT.Application.DTOs.Repair;
using TT.Application.DTOs.Sale;
using TT.Domain.Entities;

namespace TT.Application.DTOs.Cancellation
{
    public class AllCancellationsViewModel
    {
        public List<CancelledSaleItemDto> CancelledSales { get; set; } = [];
        public List<CancelledPurchaseItemDto> CancelledPurchases { get; set; } = [];
        public List<CancelledRepairItemDto> CancelledRepairs { get; set; } = [];
    }

    public class CancelledSaleItemDto
    {
        public int SaleId { get; set; }
        public DateTime SaleDate { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string SaleType { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal GrandTotal { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class CancelledPurchaseItemDto
    {
        public int PurchaseId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string PurchaseType { get; set; } = string.Empty;
        public string? SupplierName { get; set; }
        public int ItemCount { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "TL";
        public string? CancellationReason { get; set; }
    }

    public class CancelledRepairItemDto
    {
        public int RepairId { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime RepairDate { get; set; }
        public string? CustomerName { get; set; }
        public string? DeviceInfo { get; set; }
        public string? FaultDescription { get; set; }
        public decimal RepairPrice { get; set; }
        public string? CancellationReason { get; set; }
    }
}
