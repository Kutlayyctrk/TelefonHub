using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Device
{
    public class DeviceDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
