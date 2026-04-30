using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class StaffNumberService : IStaffNumberService
    {
        private readonly AppDbContext _context;

        public StaffNumberService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<string> GenerateStaffNumberAsync(int tenantId, int staffId)
        {
            // Check if already assigned
            StaffNumber? existing = await _context.StaffNumbers
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.StaffId == staffId && s.Status != DataStatus.Passive);

            if (existing != null)
                return existing.Number;

            // Tenant code: 4-digit zero-padded from TenantId (e.g. TenantId=3 -> "0003")
            string tenantCode = tenantId.ToString("D4");

            // Find the max sequential number for this tenant
            int maxSeq = await _context.StaffNumbers
                .IgnoreQueryFilters()
                .Where(s => s.TenantId == tenantId && s.Status != DataStatus.Passive)
                .CountAsync();

            int nextSeq = maxSeq + 1;
            string staffNumber = $"{tenantCode}-{nextSeq:D3}";

            // Ensure uniqueness (race condition guard)
            while (await _context.StaffNumbers
                .IgnoreQueryFilters()
                .AnyAsync(s => s.TenantId == tenantId && s.Number == staffNumber && s.Status != DataStatus.Passive))
            {
                nextSeq++;
                staffNumber = $"{tenantCode}-{nextSeq:D3}";
            }

            StaffNumber entity = new StaffNumber
            {
                TenantId = tenantId,
                StaffId = staffId,
                Number = staffNumber,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };

            _context.StaffNumbers.Add(entity);
            await _context.SaveChangesAsync();

            return staffNumber;
        }
    }
}
