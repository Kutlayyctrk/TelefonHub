using Microsoft.EntityFrameworkCore;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Persistence.ContextClasses;

using TT.Domain.Utilities;
namespace TT.Persistence.Repositories
{
    public class BarcodeSequenceRepository : IBarcodeSequenceRepository
    {
        private readonly AppDbContext _context;

        public BarcodeSequenceRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> GetNextBarcodeNumberAsync()
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    // Use raw SQL with UPDLOCK to prevent race conditions
                    var sequence = await _context.BarcodeSequences
                        .FromSqlRaw("SELECT * FROM BarcodeSequences WITH (UPDLOCK)")
                        .FirstOrDefaultAsync();

                    if (sequence == null)
                    {
                        // Seed the first row
                        sequence = new BarcodeSequence
                        {
                            LastNumber = 1,
                            UpdatedAt = TTDateTime.Now
                        };
                        _context.BarcodeSequences.Add(sequence);
                    }
                    else
                    {
                        sequence.LastNumber++;
                        sequence.UpdatedAt = TTDateTime.Now;
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return sequence.LastNumber;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }
    }
}
