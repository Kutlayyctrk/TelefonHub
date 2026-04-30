using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.ApplicationUser
{
    public class ApplicationUserDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
