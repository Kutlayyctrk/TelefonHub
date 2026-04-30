using TT.Application.DTOs.PartCategory;
using TT.Application.DTOs.RepairItem;

namespace TT.Application.DTOs.RepairModels
{
    public class RepairPartDropdownModel
    {
        public IEnumerable<PartCategoryReadDto> PartCategories { get; set; } = [];
        public List<RepairItemReadDto> RepairItems { get; set; } = [];
        public IEnumerable<Application.DTOs.Supplier.SupplierReadDto> Suppliers { get; set; } = [];
    }
}
