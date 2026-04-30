using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Part
{
    public class PartDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
