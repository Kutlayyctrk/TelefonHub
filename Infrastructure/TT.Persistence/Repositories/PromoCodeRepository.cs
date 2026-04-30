using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class PromoCodeRepository : BaseRepository<PromoCode>, IPromoCodeRepository
    {
        public PromoCodeRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<PromoCode?> GetByCodeAsync(string code)
        {
            return await _dbSet
                .Include(x => x.Usages)
                .FirstOrDefaultAsync(x => x.Code == code && x.Status != DataStatus.Passive);
        }
    }
}
