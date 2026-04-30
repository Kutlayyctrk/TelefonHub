using TT.Application.DTOs.Customer;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface ICustomerManager : IManager<Customer, CustomerCreateDto, CustomerUpdateDto, CustomerDeleteDto, CustomerReadDto>
    {
        Task<IEnumerable<CustomerReadDto>> SearchAsync(string query);
        Task<CustomerReadDto> GetOrCreateAsync(string fullName, string phoneNumber, string? email = null);
        Task<IPagedResult<CustomerReadDto>> GetSearchPagedAsync(int page, int pageSize, string? searchQuery = null);
    }
}
