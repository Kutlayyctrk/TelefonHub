using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;

namespace TT.Application.DTOs.Sale
{
    public class SaleEditCartViewModel
    {
        public SaleDetailViewModel Sale { get; set; } = null!;
        public IEnumerable<DeviceReadDto> AvailableDevices { get; set; } = [];
        public IEnumerable<DeviceBrandReadDto> Brands { get; set; } = [];
        public IEnumerable<DeviceModelReadDto> Models { get; set; } = [];
        public IEnumerable<AccessoryCategoryReadDto> Categories { get; set; } = [];
        public IEnumerable<AccessoryReadDto> AvailableAccessories { get; set; } = [];
    }
}
