using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Account
{
    public class LoginResultDto : BaseDto
    {
        public bool Succeeded { get; set; }
        public string? Token { get; set; }
        public DateTime? Expiration { get; set; }
        public IEnumerable<string> Errors { get; set; } = [];
    }
}
