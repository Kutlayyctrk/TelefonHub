using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Repair
{
    public class RepairDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
