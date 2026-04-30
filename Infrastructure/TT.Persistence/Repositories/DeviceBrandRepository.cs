using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class DeviceBrandRepository : BaseRepository<DeviceBrand>, IDeviceBrandRepository
    {
        public DeviceBrandRepository(AppDbContext context) : base(context)
        {
        }
    }
}
