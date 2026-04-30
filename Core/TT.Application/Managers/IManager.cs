using TT.Application.DTOs.Common;
using TT.Contract.Repositories;
using TT.Domain.Entities.Common;

namespace TT.Application.Managers
{
    public interface IManager<TEntity, TCreateDto, TUpdateDto, TDeleteDto, TReadDto>
        where TEntity : class, IEntity
        where TCreateDto : BaseDto
        where TUpdateDto : BaseDto, IHasId
        where TDeleteDto : BaseDto, IHasId
        where TReadDto : BaseDto
    {
        Task<TReadDto?> GetByIdAsync(int id);
        Task<IEnumerable<TReadDto>> GetAllAsync();
        Task<IPagedResult<TReadDto>> GetPagedAsync(int page, int pageSize);
        Task<TReadDto> CreateAsync(TCreateDto dto);
        Task<TReadDto> UpdateAsync(TUpdateDto dto);
        Task DeleteAsync(TDeleteDto dto);
    }
}
