using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Accessory
{
    public class AccessorySellDto : BaseDto
    {
        public int AccessoryId { get; set; }
        public int Quantity { get; set; }
        public decimal? SalePrice { get; set; }
    }
}
