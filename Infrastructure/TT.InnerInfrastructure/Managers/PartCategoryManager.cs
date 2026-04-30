using AutoMapper;
using TT.Application.DTOs.PartCategory;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class PartCategoryManager : BaseManager<PartCategory, PartCategoryCreateDto, PartCategoryUpdateDto, PartCategoryDeleteDto, PartCategoryReadDto>, IPartCategoryManager
    {
        public PartCategoryManager(IPartCategoryRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }
    }
}
