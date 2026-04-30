using TT.Application.DTOs.Customer;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;

namespace TT.Application.DTOs.RepairModels
{
    public class RepairDropdownModel
    {
        public IEnumerable<CustomerReadDto> Customers { get; set; } = [];
        public IEnumerable<DeviceBrandReadDto> Brands { get; set; } = [];
        public IEnumerable<DeviceModelReadDto> Models { get; set; } = [];
    }
}
