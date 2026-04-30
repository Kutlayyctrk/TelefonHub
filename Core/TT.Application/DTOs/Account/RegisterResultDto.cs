using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Account
{
    public class RegisterResultDto : BaseDto
    {
        public bool Succeeded { get; set; }
        public IEnumerable<string> Errors { get; set; } = [];
    }
}
