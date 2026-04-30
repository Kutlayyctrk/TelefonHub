using AutoMapper;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class DeviceBrandManager : BaseManager<DeviceBrand, DeviceBrandCreateDto, DeviceBrandUpdateDto, DeviceBrandDeleteDto, DeviceBrandReadDto>, IDeviceBrandManager
    {
        public DeviceBrandManager(IDeviceBrandRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }
    }
}
