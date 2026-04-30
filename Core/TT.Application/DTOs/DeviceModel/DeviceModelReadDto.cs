using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.DeviceModel
{
    public class DeviceModelReadDto : BaseDto
    {
        public int Id { get; set; }
        public int BrandId { get; set; }
        public string BrandName { get; set; }
        public string Name { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
