using TT.Application.DTOs.Common;

namespace TT.Application.DTOs.Supplier
{
    public class SupplierDeleteDto : BaseDto, IHasId
    {
        public int Id { get; set; }
    }
}
