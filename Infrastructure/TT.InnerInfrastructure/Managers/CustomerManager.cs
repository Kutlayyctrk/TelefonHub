using AutoMapper;
using TT.Application.DTOs.Customer;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class CustomerManager : BaseManager<Customer, CustomerCreateDto, CustomerUpdateDto, CustomerDeleteDto, CustomerReadDto>, ICustomerManager
    {
        private readonly IFeatureAccessService _featureAccess;

        public CustomerManager(ICustomerRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver, IFeatureAccessService featureAccess)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
            _featureAccess = featureAccess;
        }

        public override async Task<CustomerReadDto> CreateAsync(CustomerCreateDto dto)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            await _featureAccess.EnsureCanAddCustomerAsync(tenantId);
            return await base.CreateAsync(dto);
        }

        public async Task<IEnumerable<CustomerReadDto>> SearchAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
                return [];

            string term = query.Trim().ToLower();
            IEnumerable<Customer> customers = await _repository.GetAllAsync(
                c => c.FullName.ToLower().Contains(term) || c.PhoneNumber.Contains(term));

            return _mapper.Map<IEnumerable<CustomerReadDto>>(customers);
        }

        public async Task<IPagedResult<CustomerReadDto>> GetSearchPagedAsync(int page, int pageSize, string? searchQuery = null)
        {
            if (page < 1) page = 1;

            System.Linq.Expressions.Expression<Func<Customer, bool>>? predicate = null;

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string q = searchQuery.Trim().ToLower();
                predicate = c =>
                    c.FullName.ToLower().Contains(q) ||
                    c.PhoneNumber.Contains(q) ||
                    (c.Email != null && c.Email.ToLower().Contains(q));
            }

            var pagedEntities = await _repository.GetPagedAsync(page, pageSize, predicate);
            var mappedItems = _mapper.Map<IReadOnlyList<CustomerReadDto>>(pagedEntities.Items);
            return new PagedResult<CustomerReadDto>(mappedItems, pagedEntities.TotalCount, pagedEntities.Page, pagedEntities.PageSize);
        }

        public async Task<CustomerReadDto> GetOrCreateAsync(string fullName, string phoneNumber, string? email = null)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new ArgumentException("Telefon numarası boş olamaz.", nameof(phoneNumber));

            // Normalize phone: remove spaces, dashes, parentheses
            string normalizedPhone = new string(phoneNumber.Where(char.IsDigit).ToArray());
            if (normalizedPhone.Length > 11)
                normalizedPhone = normalizedPhone[..11];

            // Aynı telefona sahip müşteri var mı kontrol et
            var existing = await _repository.FirstOrDefaultAsync(c => c.PhoneNumber == normalizedPhone);
            if (existing != null)
                return _mapper.Map<CustomerReadDto>(existing);

            // Yoksa oluştur
            var dto = new CustomerCreateDto
            {
                FullName = fullName.Trim(),
                PhoneNumber = normalizedPhone,
                Email = email
            };

            return await CreateAsync(dto);
        }
    }
}
