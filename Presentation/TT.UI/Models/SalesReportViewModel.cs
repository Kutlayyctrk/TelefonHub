namespace TT.UI.Models
{
    public class SalesReportViewModel
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Aksesuar Satışları
        public List<AccessorySaleItem> AccessorySales { get; set; } = [];
        public decimal AccessoryTotalRevenue => AccessorySales.Sum(x => x.TotalSalePrice);
        public decimal AccessoryTotalCost => AccessorySales.Sum(x => x.TotalPurchasePrice);
        public decimal AccessoryTotalProfit => AccessorySales.Sum(x => x.Profit);

        // Kullanılan Yedek Parçalar (tamirde kullanılan) - sadece maliyet hesabı için tutulur
        public List<PartUsageItem> PartUsages { get; set; } = [];
        public decimal PartTotalCost => PartUsages.Sum(x => x.TotalPurchasePrice);

        // Tamamlanan Tamirler (detay listesi)
        public List<RepairReportItem> RepairItems { get; set; } = [];

        // Cihaz Satışları (2. El + Sıfır)
        public List<DeviceSaleItem> DeviceSales { get; set; } = [];
        public decimal DeviceTotalRevenue => DeviceSales.Sum(x => x.TotalRevenue);
        public decimal DeviceTotalCost => DeviceSales.Sum(x => x.TotalCost);
        public decimal DeviceTotalProfit => DeviceSales.Sum(x => x.Profit);

        // 2. El Cihaz Ayrımı
        public decimal SecondHandDeviceRevenue => DeviceSales.Where(x => x.IsSecondHand).Sum(x => x.TotalRevenue);
        public decimal SecondHandDeviceCost => DeviceSales.Where(x => x.IsSecondHand).Sum(x => x.TotalCost);
        public decimal SecondHandDeviceProfit => DeviceSales.Where(x => x.IsSecondHand).Sum(x => x.Profit);
        public int SecondHandDeviceCount => DeviceSales.Count(x => x.IsSecondHand);

        // Sıfır Cihaz Ayrımı
        public decimal NewDeviceRevenue => DeviceSales.Where(x => !x.IsSecondHand).Sum(x => x.TotalRevenue);
        public decimal NewDeviceCost => DeviceSales.Where(x => !x.IsSecondHand).Sum(x => x.TotalCost);
        public decimal NewDeviceProfit => DeviceSales.Where(x => !x.IsSecondHand).Sum(x => x.Profit);
        public int NewDeviceCount => DeviceSales.Count(x => !x.IsSecondHand);

        // Tamir Geliri (RepairPrice toplamı)
        public decimal RepairTotalRevenue { get; set; }

        // Giderler (Expense modülünden)
        public decimal TotalExpenses { get; set; }

        // KDV & Komisyon Kesintileri
        public decimal TotalVatAmount { get; set; }
        public decimal TotalCommissionAmount { get; set; }
        public decimal TotalVatCommission => TotalVatAmount + TotalCommissionAmount;

        // Stok Alım Gideri (o dönemde yapılan alımlar)
        public decimal PurchaseTotalAmount { get; set; }

        // Sayılar
        public int CompletedRepairCount { get; set; }
        public int SoldAccessoryCount => AccessorySales.Sum(x => x.QuantitySold);
        public int SoldDeviceCount => DeviceSales.Count;
        public int UsedPartCount => PartUsages.Sum(x => x.QuantityUsed);

        // Genel Toplam (taban gelirler - KDV/Komisyon hariç)
        public decimal GrandTotalRevenue => AccessoryTotalRevenue + RepairTotalRevenue + DeviceTotalRevenue;
        public decimal GrandTotalCost => AccessoryTotalCost + PartTotalCost + DeviceTotalCost;
        public decimal GrandTotalProfit => GrandTotalRevenue - GrandTotalCost;

        // Brüt Kâr Marjı (%)
        public decimal GrossProfitMargin => GrandTotalRevenue > 0 ? (GrandTotalProfit / GrandTotalRevenue * 100) : 0;

        // Net Kâr = Brüt Kâr - İşletme Giderleri - KDV & Komisyon
        public decimal NetProfit => GrandTotalProfit - TotalExpenses - TotalVatCommission;

        // Net Kâr Marjı (%)
        public decimal NetProfitMargin => GrandTotalRevenue > 0 ? (NetProfit / GrandTotalRevenue * 100) : 0;

        public bool HasData => AccessorySales.Any(x => x.QuantitySold > 0) || PartUsages.Count > 0 || DeviceSales.Count > 0 || CompletedRepairCount > 0;
    }

    public class RepairReportItem
    {
        public int RepairId { get; set; }
        public string CustomerName { get; set; } = "";
        public string DeviceName { get; set; } = "";
        public decimal Revenue { get; set; }    // RepairPrice
        public decimal PartCost { get; set; }   // TotalCost (parça maliyeti)
        public decimal VatAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal Profit { get; set; }     // TotalProfit
    }
}
