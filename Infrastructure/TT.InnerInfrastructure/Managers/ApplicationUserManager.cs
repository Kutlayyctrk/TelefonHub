using AutoMapper;
using TT.Application.DTOs.ApplicationUser;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class ApplicationUserManager : BaseManager<ApplicationUser, ApplicationUserCreateDto, ApplicationUserUpdateDto, ApplicationUserDeleteDto, ApplicationUserReadDto>, IApplicationUserManager
    {
        public ApplicationUserManager(IApplicationUserRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public override Task<ApplicationUserReadDto> CreateAsync(ApplicationUserCreateDto dto)
        {
            throw new InvalidOperationException("Kullanici olusturma islemi icin IAccountService.RegisterAsync kullaniniz.");
        }

        public override Task<ApplicationUserReadDto> UpdateAsync(ApplicationUserUpdateDto dto)
        {
            throw new InvalidOperationException("Kullanici guncelleme islemi icin UserManager<ApplicationUser> kullaniniz.");
        }

        public override Task DeleteAsync(ApplicationUserDeleteDto dto)
        {
            throw new InvalidOperationException("Kullanici silme islemi icin UserManager<ApplicationUser> kullaniniz.");
        }
    }
}
