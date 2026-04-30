using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Customer
{
    public class CustomerDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
