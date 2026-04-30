using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceModel
{
    public class DeviceModelDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
