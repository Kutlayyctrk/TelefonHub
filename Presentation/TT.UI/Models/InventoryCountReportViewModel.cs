namespace TT.UI.Models
{
    public class InventoryCountReportViewModel
    {
        public bool IsSubmitted { get; set; }

        public List<InventoryCountPartItem> Parts { get; set; } = [];
        public List<InventoryCountAccessoryItem> Accessories { get; set; } = [];
        public List<InventoryCountDeviceItem> SecondHandDevices { get; set; } = [];
        public List<InventoryCountDeviceItem> NewDevices { get; set; } = [];

        public decimal TotalPartSurplusCost => Parts.Where(x => x.Difference > 0).Sum(x => x.Difference * x.PurchasePrice);
        public decimal TotalPartShortageCost => Parts.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.PurchasePrice);
        public decimal TotalPartSurplusSaleValue => Parts.Where(x => x.Difference > 0).Sum(x => x.Difference * x.SalePrice);
        public decimal TotalPartShortageSaleValue => Parts.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.SalePrice);

        public decimal TotalAccessorySurplusCost => Accessories.Where(x => x.Difference > 0).Sum(x => x.Difference * x.PurchasePrice);
        public decimal TotalAccessoryShortageCost => Accessories.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.PurchasePrice);
        public decimal TotalAccessorySurplusSaleValue => Accessories.Where(x => x.Difference > 0).Sum(x => x.Difference * x.SalePrice);
        public decimal TotalAccessoryShortageSaleValue => Accessories.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.SalePrice);

        public decimal TotalSecondHandDeviceSurplusCost => SecondHandDevices.Where(x => x.Difference > 0).Sum(x => x.Difference * x.PurchasePrice);
        public decimal TotalSecondHandDeviceShortageCost => SecondHandDevices.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.PurchasePrice);
        public decimal TotalSecondHandDeviceSurplusSaleValue => SecondHandDevices.Where(x => x.Difference > 0).Sum(x => x.Difference * x.SalePrice);
        public decimal TotalSecondHandDeviceShortageSaleValue => SecondHandDevices.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.SalePrice);

        public decimal TotalNewDeviceSurplusCost => NewDevices.Where(x => x.Difference > 0).Sum(x => x.Difference * x.PurchasePrice);
        public decimal TotalNewDeviceShortageCost => NewDevices.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.PurchasePrice);
        public decimal TotalNewDeviceSurplusSaleValue => NewDevices.Where(x => x.Difference > 0).Sum(x => x.Difference * x.SalePrice);
        public decimal TotalNewDeviceShortageSaleValue => NewDevices.Where(x => x.Difference < 0).Sum(x => Math.Abs(x.Difference) * x.SalePrice);

        public bool HasDiscrepancies => Parts.Any(x => x.Difference != 0) || Accessories.Any(x => x.Difference != 0)
            || SecondHandDevices.Any(x => x.Difference != 0) || NewDevices.Any(x => x.Difference != 0);
        public bool HasData => Parts.Count > 0 || Accessories.Count > 0 || SecondHandDevices.Count > 0 || NewDevices.Count > 0;
    }
}
