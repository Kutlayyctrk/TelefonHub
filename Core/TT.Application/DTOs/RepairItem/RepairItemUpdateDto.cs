using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.RepairItem
{
    public class RepairItemUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
    }
}
