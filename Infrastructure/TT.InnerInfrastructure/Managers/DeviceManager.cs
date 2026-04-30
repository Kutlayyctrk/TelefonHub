using TT.Domain.Utilities;
using AutoMapper;
using TT.Application.DTOs.Device;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class DeviceManager : BaseManager<Device, DeviceCreateDto, DeviceUpdateDto, DeviceDeleteDto, DeviceReadDto>, IDeviceManager
    {
        private readonly IFeatureAccessService _featureAccess;
        private readonly IDeviceRepository _deviceRepository;

        public DeviceManager(IDeviceRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver, IFeatureAccessService featureAccess)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
            _featureAccess = featureAccess;
            _deviceRepository = repository;
        }

        public override async Task<DeviceReadDto> CreateAsync(DeviceCreateDto dto)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            await _featureAccess.EnsureCanAddDeviceAsync(tenantId);
            return await base.CreateAsync(dto);
        }

        public override async Task DeleteAsync(DeviceDeleteDto dto)
        {
            int id = dto.Id;
            Device? entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Cihaz bulunamadý. Id: {id}");

            if (entity.IsSold)
                throw new InvalidOperationException("Satýlmýþ bir cihaz silinemez. Önce satýþý iptal edin.");

            _repository.Delete(entity);
            await _unitOfWork.CommitAsync();
        }

        public override async Task<DeviceReadDto> UpdateAsync(DeviceUpdateDto dto)
        {
            int id = dto.Id;
            Device? entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Cihaz bulunamadý. Id: {id}");

            bool wasSold = entity.IsSold;
            DateTime? existingSoldDate = entity.SoldDate;
            _mapper.Map(dto, entity);

            // Auto-set SoldDate when IsSold transitions to true
            if (entity.IsSold && !wasSold && !entity.SoldDate.HasValue)
            {
                entity.SoldDate = TTDateTime.Now;
            }

            // Preserve existing SoldDate if IsSold stays true and form didn't provide a date
            if (entity.IsSold && wasSold && !entity.SoldDate.HasValue && existingSoldDate.HasValue)
            {
                entity.SoldDate = existingSoldDate;
            }

            // Clear SoldDate if unmarked as sold
            if (!entity.IsSold)
            {
                entity.SoldDate = null;
            }

            _repository.Update(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<DeviceReadDto>(entity);
        }

        public async Task<IEnumerable<DeviceReadDto>> GetUnsoldAsync()
        {
            IEnumerable<Device> devices = await _deviceRepository.GetFilteredAsync(d => !d.IsSold);
            return _mapper.Map<IEnumerable<DeviceReadDto>>(devices);
        }

        public async Task<IEnumerable<DeviceReadDto>> GetSoldInDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            IEnumerable<Device> devices = await _deviceRepository.GetFilteredAsync(d =>
                d.IsSold &&
                d.SoldDate.HasValue &&
                d.SoldDate.Value >= startDate &&
                d.SoldDate.Value < endDate);
            return _mapper.Map<IEnumerable<DeviceReadDto>>(devices);
        }

        public async Task<(int TotalCount, decimal TotalCost, decimal TotalSaleValue)> GetInventoryValueStatsAsync(bool isSecondHand)
        {
            return await _deviceRepository.GetInventoryValueStatsAsync(isSecondHand);
        }
    }
}
