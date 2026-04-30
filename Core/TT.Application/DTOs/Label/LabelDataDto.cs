using TT.Application.Enums;

namespace TT.Application.DTOs.Label
{
    public class LabelDataDto
    {
        public required string BarcodeNumber { get; set; }
        public required LabelProductType ProductType { get; set; }

        public decimal SalePrice { get; set; }

        // Sıfır Cihaz fields
        public string? BrandName { get; set; }
        public string? ModelName { get; set; }
        public string? Category { get; set; }

        // 2. El Cihaz fields (also uses BrandName, ModelName)
        public string? Condition { get; set; }
        public bool HasInvoice { get; set; }
        public bool HasBox { get; set; }
        public DateTime? WarrantyEndDate { get; set; }
        public int? BatteryPercentage { get; set; }
        public int? WarrantyMonths { get; set; }

        // Aksesuar fields
        public string? ProductName { get; set; }
        public string? CategoryName { get; set; }

        // Tamir fields
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? RepairTrackingNumber { get; set; }
        public string? FaultDescription { get; set; }


        public bool IncludeBarcode { get; set; } = true;

        // Branding
        public string? CompanyName { get; set; }
    }
}
