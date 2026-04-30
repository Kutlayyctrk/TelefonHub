using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class SaleRepository : BaseRepository<Sale>, ISaleRepository
    {
        public SaleRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<Sale?> GetByIdWithItemsAsync(int id)
        {
            return await _dbSet
                .Include(s => s.SaleItems)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsCancelled);
        }

        public async Task<Sale?> GetByIdIncludingCancelledAsync(int id)
        {
            return await _dbSet
                .Include(s => s.SaleItems)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<IEnumerable<Sale>> GetSalesInDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Include(s => s.SaleItems)
                .Where(s => !s.IsCancelled && s.CreatedDate >= startDate && s.CreatedDate < endDate)
                .OrderByDescending(s => s.CreatedDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Sale>> GetCancelledSalesInDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _dbSet
                .Include(s => s.SaleItems)
                .Where(s => s.IsCancelled && s.CreatedDate >= startDate && s.CreatedDate < endDate)
                .OrderByDescending(s => s.CancelledAt)
                .ToListAsync();
        }

        public Task AssignStaffToSaleAsync(int saleId, int staffId)
        {
            _context.SaleStaffAssignments.Add(new SaleStaffAssignment
            {
                SaleId = saleId,
                StaffId = staffId,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            });
            return Task.CompletedTask;
        }

        public async Task<(int StaffId, string StaffName)?> GetAssignedStaffAsync(int saleId)
        {
            var assignment = await _context.SaleStaffAssignments
                .Where(a => a.SaleId == saleId)
                .Select(a => new { a.StaffId, a.Staff.FullName })
                .FirstOrDefaultAsync();

            if (assignment == null) return null;
            return (assignment.StaffId, assignment.FullName);
        }

        public void RemoveSaleItem(SaleItem saleItem)
        {
            _context.Set<SaleItem>().Remove(saleItem);
        }

        public async Task<IEnumerable<Sale>> SearchSalesAsync(string query)
        {
            string q = query.Trim().ToLower();
            return await _dbSet
                .Include(s => s.SaleItems)
                .Where(s => !s.IsCancelled && (
                    (s.CustomerName != null && s.CustomerName.ToLower().Contains(q)) ||
                    s.SaleItems.Any(si => si.ItemName.ToLower().Contains(q))
                ))
                .OrderByDescending(s => s.CreatedDate)
                .Take(200)
                .ToListAsync();
        }
    }
}
