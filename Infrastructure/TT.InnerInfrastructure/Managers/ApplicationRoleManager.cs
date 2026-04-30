using AutoMapper;
using TT.Application.DTOs.ApplicationRole;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class ApplicationRoleManager : BaseManager<ApplicationRole, ApplicationRoleCreateDto, ApplicationRoleUpdateDto, ApplicationRoleDeleteDto, ApplicationRoleReadDto>, IApplicationRoleManager
    {
        public ApplicationRoleManager(IApplicationRoleRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public override Task<ApplicationRoleReadDto> CreateAsync(ApplicationRoleCreateDto dto)
        {
            throw new InvalidOperationException("Rol olusturma islemi icin RoleManager<ApplicationRole> kullaniniz.");
        }

        public override Task<ApplicationRoleReadDto> UpdateAsync(ApplicationRoleUpdateDto dto)
        {
            throw new InvalidOperationException("Rol guncelleme islemi icin RoleManager<ApplicationRole> kullaniniz.");
        }

        public override Task DeleteAsync(ApplicationRoleDeleteDto dto)
        {
            throw new InvalidOperationException("Rol silme islemi icin RoleManager<ApplicationRole> kullaniniz.");
        }
    }
}
