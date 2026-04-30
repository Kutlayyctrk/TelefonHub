using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.RepairItem
{
    public class RepairItemCreateDto : BaseDto
    {
        public int RepairId { get; set; }
        public int PartId { get; set; }
        public int Quantity { get; set; }
    }
}
