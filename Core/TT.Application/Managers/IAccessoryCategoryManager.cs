using TT.Application.DTOs.AccessoryCategory;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IAccessoryCategoryManager : IManager<AccessoryCategory, AccessoryCategoryCreateDto, AccessoryCategoryUpdateDto, AccessoryCategoryDeleteDto, AccessoryCategoryReadDto>
    {
    }
}
