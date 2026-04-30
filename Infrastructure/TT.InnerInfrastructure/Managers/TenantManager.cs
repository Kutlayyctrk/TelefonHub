using AutoMapper;
using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Tenant;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Managers
{
    public class TenantManager : BaseManager<Tenant, TenantCreateDto, TenantUpdateDto, TenantDeleteDto, TenantReadDto>, ITenantManager
    {
        private readonly ISuperAdminRepository _superAdminRepository;

        public TenantManager(
            ITenantRepository repository, 
            IUnitOfWork unitOfWork, 
            IMapper mapper, 
            ITenantResolver tenantResolver,
            ISuperAdminRepository superAdminRepository)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
            _superAdminRepository = superAdminRepository;
        }

        public override async Task<TenantReadDto> CreateAsync(TenantCreateDto dto)
        {
            // Uniqueness checks
            if (await _repository.AnyAsync(t => t.Email == dto.Email))
                throw new InvalidOperationException("Bu e-posta adresiyle zaten bir işletme kayıtlı.");

            if (await _repository.AnyAsync(t => t.Phone == dto.Phone))
                throw new InvalidOperationException("Bu telefon numarasıyla zaten bir işletme kayıtlı.");

            // Read trial days from DB via SuperAdminRepository (bypasses tenant filter)
            var trialPlan = await _superAdminRepository.GetPlanDefinitionByTypeAsync(SubscriptionPlan.Trial);
            int trialDays = trialPlan?.TrialDays ?? 3;

            Tenant entity = _mapper.Map<Tenant>(dto);

            entity.Plan = SubscriptionPlan.Trial;
            entity.TrialStartDate = DateTime.UtcNow;
            entity.TrialEndDate = DateTime.UtcNow.AddDays(trialDays);

            // Trial gets Solo-level access
            entity.MaxRepairs = 0;    // Unlimited
            entity.MaxCustomers = 0;  // Unlimited
            entity.MaxUsers = 1;
            entity.MaxDevices = 0;
            entity.MaxBranches = 1;
            entity.MaxSalesPersonnel = 0;

            // Feature flags - Trial matches Solo
            entity.HasReports = true;
            entity.HasDetailedReports = true;
            entity.HasExpenseManagement = true;
            entity.HasStaffRoles = false;
            entity.HasStaffGoals = false;
            entity.PrioritySupport = false;
            entity.HasMobileBarcodeSales = false;
            entity.HasSuspiciousTransaction = false;
            entity.MaxBarcodeLabels = 0;  // Unlimited
            entity.MaxSMS = null;         // Not available
            entity.MaxPDFCatalogs = 0;     // Unlimited;

            // Usage tracking
            entity.CurrentRepairsThisMonth = 0;
            entity.CurrentBarcodesThisMonth = 0;
            entity.CurrentSMSThisMonth = 0;
            entity.CurrentPDFsThisMonth = 0;
            entity.UsageResetDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            await _repository.AddAsync(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<TenantReadDto>(entity);
        }

        public async Task SetOwnerUserIdAsync(int tenantId, int userId)
        {
            Tenant? entity = await _repository.GetByIdAsync(tenantId);
            if (entity != null)
            {
                entity.OwnerUserId = userId;
                _repository.Update(entity);
                await _unitOfWork.CommitAsync();
            }
        }
    }
}
