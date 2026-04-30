using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Customer
{
    public class CustomerReadDto : BaseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string? Email { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
