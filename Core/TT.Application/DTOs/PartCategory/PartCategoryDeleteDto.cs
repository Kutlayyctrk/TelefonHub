using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.PartCategory
{
    public class PartCategoryDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
