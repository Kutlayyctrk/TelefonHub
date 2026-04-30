using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class AccessoryCategoryRepository : BaseRepository<AccessoryCategory>, IAccessoryCategoryRepository
    {
        public AccessoryCategoryRepository(AppDbContext context) : base(context)
        {
        }
    }
}
