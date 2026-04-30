using System.Collections.Generic;

namespace TT.UI.Models
{
    public class InventoryValueReportViewModel
    {
        public List<InventoryValueCategoryItem> Categories { get; set; } = new List<InventoryValueCategoryItem>();
        
        public int TotalItems { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalSaleValue { get; set; }
        
        // Potential gross profit margin
        public decimal PotentialProfit => TotalSaleValue - TotalCost;
    }

    public class InventoryValueCategoryItem
    {
        public string CategoryName { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public decimal TotalCost { get; set; }
        public decimal TotalSaleValue { get; set; }
        public decimal PotentialProfit => TotalSaleValue - TotalCost;
    }
}
