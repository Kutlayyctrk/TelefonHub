using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class DeviceModelRepository : BaseRepository<DeviceModel>, IDeviceModelRepository
    {
        public DeviceModelRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<DeviceModel> QueryWithIncludes()
        {
            return _dbSet.Include(dm => dm.Brand);
        }

        public override async Task<DeviceModel?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id && x.Status != DataStatus.Passive);
        }

        public override async Task<IEnumerable<DeviceModel>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }
    }
}
