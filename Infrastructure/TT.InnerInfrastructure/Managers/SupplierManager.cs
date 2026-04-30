using AutoMapper;
using TT.Application.DTOs.Supplier;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class SupplierManager : BaseManager<Supplier, SupplierCreateDto, SupplierUpdateDto, SupplierDeleteDto, SupplierReadDto>, ISupplierManager
    {
        public SupplierManager(ISupplierRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }
    }
}
