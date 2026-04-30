using AutoMapper;
using TT.Application.DTOs.DeviceModel;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class DeviceModelManager : BaseManager<DeviceModel, DeviceModelCreateDto, DeviceModelUpdateDto, DeviceModelDeleteDto, DeviceModelReadDto>, IDeviceModelManager
    {
        public DeviceModelManager(IDeviceModelRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }
    }
}
