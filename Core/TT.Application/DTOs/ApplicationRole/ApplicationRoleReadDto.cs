using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.ApplicationRole
{
    public class ApplicationRoleReadDto : BaseDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
