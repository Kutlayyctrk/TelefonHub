using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.DTOs.Supplier;

namespace TT.Application.DTOs.Purchase
{
    public class PurchaseCreateModel
    {
        public IEnumerable<DeviceBrandReadDto> Brands { get; set; } = [];
        public IEnumerable<DeviceModelReadDto> Models { get; set; } = [];
        public IEnumerable<SupplierReadDto> Suppliers { get; set; } = [];
        public IEnumerable<AccessoryCategoryReadDto> AccCategories { get; set; } = [];
        public IEnumerable<AccessoryReadDto> Accessories { get; set; } = [];
        public IEnumerable<PartCategoryReadDto> PartCategories { get; set; } = [];
        public IEnumerable<PartReadDto> Parts { get; set; } = [];
    }
}
