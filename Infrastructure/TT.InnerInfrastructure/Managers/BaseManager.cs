using AutoMapper;
using TT.Application.DTOs.Common;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities.Common;

namespace TT.InnerInfrastructure.Managers
{
    public abstract class BaseManager<TEntity, TCreateDto, TUpdateDto, TDeleteDto, TReadDto>
        : IManager<TEntity, TCreateDto, TUpdateDto, TDeleteDto, TReadDto>
        where TEntity : class, IEntity
        where TCreateDto : BaseDto
        where TUpdateDto : BaseDto, IHasId
        where TDeleteDto : BaseDto, IHasId
        where TReadDto : BaseDto
    {
        protected readonly IRepository<TEntity> _repository;
        protected readonly IUnitOfWork _unitOfWork;
        protected readonly IMapper _mapper;
        protected readonly ITenantResolver _tenantResolver;

        protected BaseManager(IRepository<TEntity> repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _tenantResolver = tenantResolver;
        }

        public virtual async Task<TReadDto?> GetByIdAsync(int id)
        {
            TEntity? entity = await _repository.GetByIdAsync(id);
            if (entity == null) return null;
            return _mapper.Map<TReadDto>(entity);
        }

        public virtual async Task<IEnumerable<TReadDto>> GetAllAsync()
        {
            IEnumerable<TEntity> entities = await _repository.GetAllAsync();
            return _mapper.Map<IEnumerable<TReadDto>>(entities);
        }

        public virtual async Task<IPagedResult<TReadDto>> GetPagedAsync(int page, int pageSize)
        {
            IPagedResult<TEntity> pagedEntities = await _repository.GetPagedAsync(page, pageSize);
            IReadOnlyList<TReadDto> mappedItems = _mapper.Map<IReadOnlyList<TReadDto>>(pagedEntities.Items);
            return new PagedResult<TReadDto>(mappedItems, pagedEntities.TotalCount, pagedEntities.Page, pagedEntities.PageSize);
        }

        public virtual async Task<TReadDto> CreateAsync(TCreateDto dto)
        {
            TEntity? entity = _mapper.Map<TEntity>(dto);

            if (entity is ITenantEntity tenantEntity)
            {
                int tenantId = _tenantResolver.GetCurrentTenantId();
                if (tenantId <= 0)
                    throw new InvalidOperationException("TenantId bulunamadi. Lutfen tekrar giris yapiniz.");
                tenantEntity.TenantId = tenantId;
            }

            await _repository.AddAsync(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<TReadDto>(entity);
        }

        public virtual async Task<TReadDto> UpdateAsync(TUpdateDto dto)
        {
            int id = dto.Id;
            TEntity? entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{typeof(TEntity).Name} bulunamadi. Id: {id}");

            _mapper.Map(dto, entity);
            _repository.Update(entity);
            await _unitOfWork.CommitAsync();
            return _mapper.Map<TReadDto>(entity);
        }

        public virtual async Task DeleteAsync(TDeleteDto dto)
        {
            int id = dto.Id;
            TEntity? entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{typeof(TEntity).Name} bulunamadi. Id: {id}");

            _repository.Delete(entity);
            await _unitOfWork.CommitAsync();
        }
    }
}
