using TT.Application.DTOs.Common;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Supplier
{
    public class SupplierReadDto : BaseDto
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string? ContactPerson { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public SupplierType SupplierType { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
