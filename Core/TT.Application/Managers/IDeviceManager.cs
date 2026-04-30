using TT.Application.DTOs.Device;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IDeviceManager : IManager<Device, DeviceCreateDto, DeviceUpdateDto, DeviceDeleteDto, DeviceReadDto>
    {
        Task<IEnumerable<DeviceReadDto>> GetUnsoldAsync();
        Task<IEnumerable<DeviceReadDto>> GetSoldInDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync(bool isSecondHand);
    }
}
