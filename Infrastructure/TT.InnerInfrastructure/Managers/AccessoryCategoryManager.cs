using AutoMapper;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class AccessoryCategoryManager : BaseManager<AccessoryCategory, AccessoryCategoryCreateDto, AccessoryCategoryUpdateDto, AccessoryCategoryDeleteDto, AccessoryCategoryReadDto>, IAccessoryCategoryManager
    {
        public AccessoryCategoryManager(IAccessoryCategoryRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }
    }
}
