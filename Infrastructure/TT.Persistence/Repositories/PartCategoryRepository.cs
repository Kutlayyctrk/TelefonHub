using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class PartCategoryRepository : BaseRepository<PartCategory>, IPartCategoryRepository
    {
        public PartCategoryRepository(AppDbContext context) : base(context)
        {
        }
    }
}
