using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class RepairRepository : BaseRepository<Repair>, IRepairRepository
    {
        public RepairRepository(AppDbContext context) : base(context)
        {
        }

        private IQueryable<Repair> QueryWithIncludes()
        {
            return _dbSet
                .Include(r => r.Customer)
                .Include(r => r.DeviceBrand)
                .Include(r => r.DeviceModel);
        }

        public override async Task<Repair?> GetByIdAsync(int id)
        {
            return await QueryWithIncludes()
                .FirstOrDefaultAsync(x => x.Id == id && x.Status != DataStatus.Passive);
        }

        public override async Task<IEnumerable<Repair>> GetAllAsync()
        {
            return await QueryWithIncludes()
                .AsNoTracking()
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public override async Task<IPagedResult<Repair>> GetPagedAsync(int page, int pageSize, Expression<Func<Repair, bool>>? filter = null)
        {
            IQueryable<Repair> query = QueryWithIncludes()
                .AsNoTracking()
                .Where(x => x.Status != DataStatus.Passive);

            if (filter != null)
                query = query.Where(filter);

            int totalCount = await query.CountAsync();

            List<Repair> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Repair>(items, totalCount, page, pageSize);
        }

        public override async Task<IEnumerable<Repair>> GetAllAsync(Expression<Func<Repair, bool>> predicate)
        {
            return await QueryWithIncludes()
                .AsNoTracking()
                .Where(predicate)
                .Where(x => x.Status != DataStatus.Passive)
                .ToListAsync();
        }

        public async Task<int> CountByStatusAsync(RepairStatus status)
        {
            return await _dbSet
                .Where(x => x.Status != DataStatus.Passive)
                .CountAsync(x => x.RepairStatus == status);
        }

        public async Task<List<RepairDeadlineProjection>> GetActiveDeadlinesAsync()
        {
            return await _dbSet
                .AsNoTracking()
                .Include(r => r.Customer)
                .Where(x => x.Status != DataStatus.Passive)
                .Where(x => x.RepairStatus != RepairStatus.Delivered && x.RepairStatus != RepairStatus.Repaired)
                .Select(r => new RepairDeadlineProjection
                {
                    Id = r.Id,
                    CustomerName = r.Customer != null ? r.Customer.FullName : null,
                    DeliveryDeadline = r.DeliveryDeadline,
                    RepairStatus = r.RepairStatus
                })
                .ToListAsync();
        }

        public async Task<int> GetMaxTrackingSequenceAsync(int tenantId)
        {
            string prefix = $"T-{tenantId:D5}-";

            // Use raw SQL with UPDLOCK + HOLDLOCK within an explicit transaction
            // to serialize tracking number generation per tenant and prevent race conditions
            var maxSeq = await _context.Database
                .SqlQueryRaw<int>(
                    @"SELECT ISNULL(MAX(CAST(SUBSTRING(RepairTrackingNumber, LEN({0}) + 1, 6) AS INT)), 0) AS [Value]
                      FROM Repairs WITH (UPDLOCK, HOLDLOCK)
                      WHERE TenantId = {1}
                        AND RepairTrackingNumber IS NOT NULL
                        AND RepairTrackingNumber LIKE {2}",
                    prefix, tenantId, prefix + "%")
                .FirstOrDefaultAsync();

            return maxSeq;
        }
    }
}
