using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.RepairItem
{
    public class RepairItemDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
