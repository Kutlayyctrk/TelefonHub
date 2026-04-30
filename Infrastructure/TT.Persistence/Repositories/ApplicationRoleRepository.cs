using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class ApplicationRoleRepository : BaseRepository<ApplicationRole>, IApplicationRoleRepository
    {
        public ApplicationRoleRepository(AppDbContext context) : base(context)
        {
        }
    }
}
