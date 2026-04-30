using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.ApplicationRole
{
    public class ApplicationRoleUpdateDto : BaseDto, IHasId
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
