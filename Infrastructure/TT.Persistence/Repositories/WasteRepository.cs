using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class WasteRepository : BaseRepository<WasteRecord>, IWasteRepository
    {
        public WasteRepository(AppDbContext context) : base(context)
        {
        }
    }
}
