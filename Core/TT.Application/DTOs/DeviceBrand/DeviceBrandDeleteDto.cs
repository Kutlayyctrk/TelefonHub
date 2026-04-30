using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceBrand
{
    public class DeviceBrandDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
