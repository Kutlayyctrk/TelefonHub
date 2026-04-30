using TT.Application.DTOs.Supplier;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface ISupplierManager : IManager<Supplier, SupplierCreateDto, SupplierUpdateDto, SupplierDeleteDto, SupplierReadDto>
    {
    }
}
