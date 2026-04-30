using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.RepairItem
{
    public class RepairItemReadDto : BaseDto
    {
        public int Id { get; set; }
        public int RepairId { get; set; }
        public int PartId { get; set; }
        public string PartName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPurchasePrice { get; set; }
        public decimal TotalPurchasePrice => Quantity * UnitPurchasePrice;
    }
}
