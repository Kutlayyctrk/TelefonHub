using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Accessory
{
    public class AccessoryDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
