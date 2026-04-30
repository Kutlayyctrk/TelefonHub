using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class RecurringExpenseGeneratorService : BackgroundService
    {
        private const int BatchSize = 50;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RecurringExpenseGeneratorService> _logger;
        private readonly string _instanceId = $"{Environment.MachineName}_{Guid.NewGuid():N}";

        public RecurringExpenseGeneratorService(
            IServiceScopeFactory scopeFactory,
            ILogger<RecurringExpenseGeneratorService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("RecurringExpenseGeneratorService started (Instance={InstanceId}).", _instanceId);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var lockScope = _scopeFactory.CreateScope();
                    SqlDistributedLockManager lockManager = lockScope.ServiceProvider.GetRequiredService<SqlDistributedLockManager>();
                    const string lockName = "RecurringExpenseGeneratorService";

                    if (await lockManager.TryAcquireLockAsync(lockName, _instanceId, TimeSpan.FromHours(23), stoppingToken))
                    {
                        try
                        {
                            await GenerateRecurringExpensesAsync(stoppingToken);
                        }
                        finally
                        {
                            await lockManager.ReleaseLockAsync(lockName, _instanceId, stoppingToken);
                        }
                    }
                    else
                    {
                        _logger.LogInformation("RecurringExpenseGeneratorService: another instance holds the lock. Skipping this cycle.");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating recurring expenses.");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task GenerateRecurringExpensesAsync(CancellationToken stoppingToken)
        {
            DateTime today = DateTime.UtcNow.Date;

            // Step 1: Fetch only template IDs (lightweight query, short-lived context)
            List<int> templateIds;
            using (var idScope = _scopeFactory.CreateScope())
            {
                AppDbContext idContext = idScope.ServiceProvider.GetRequiredService<AppDbContext>();
                templateIds = await idContext.Expenses
                    .IgnoreQueryFilters()
                    .Where(e => e.IsRecurring
                        && e.ParentExpenseId == null
                        && e.Status != DataStatus.Passive
                        && e.Period != ExpensePeriod.OneTime)
                    .Select(e => e.Id)
                    .ToListAsync(stoppingToken);
            }

            _logger.LogInformation("RecurringExpenseGenerator: found {Count} templates to process.", templateIds.Count);

            // Step 2: Process in batches — each batch gets its own scope/context
            for (int i = 0; i < templateIds.Count; i += BatchSize)
            {
                if (stoppingToken.IsCancellationRequested) break;

                List<int> batchIds = templateIds.Skip(i).Take(BatchSize).ToList();

                try
                {
                    await ProcessBatchAsync(batchIds, today, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing batch starting at index {Index}.", i);
                }
            }

            _logger.LogInformation("Recurring expense generation completed at {Time}.", DateTime.UtcNow);
        }

        private async Task ProcessBatchAsync(List<int> templateIds, DateTime today, CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            List<Expense> templates = await context.Expenses
                .IgnoreQueryFilters()
                .Where(e => templateIds.Contains(e.Id))
                .AsNoTracking()
                .ToListAsync(stoppingToken);

            // Collect all parent IDs for a single bulk duplicate check
            List<int> parentIds = templates.Select(t => t.Id).ToList();
            HashSet<(int ParentId, DateTime Date)> existingSet = (await context.Expenses
                .IgnoreQueryFilters()
                .Where(e => e.ParentExpenseId != null
                    && parentIds.Contains(e.ParentExpenseId.Value)
                    && e.ExpenseDate == today
                    && e.Status != DataStatus.Passive)
                .Select(e => new { e.ParentExpenseId, e.ExpenseDate })
                .ToListAsync(stoppingToken))
                .Select(x => (ParentId: x.ParentExpenseId!.Value, Date: x.ExpenseDate))
                .ToHashSet();

            int created = 0;

            foreach (Expense template in templates)
            {
                List<DateTime> datesToGenerate = GetDatesToGenerate(template, today);

                foreach (DateTime targetDate in datesToGenerate)
                {
                    if (existingSet.Contains((template.Id, targetDate)))
                        continue;

                    Expense childExpense = new Expense
                    {
                        TenantId = template.TenantId,
                        ExpenseCategory = template.ExpenseCategory,
                        CustomCategoryName = template.CustomCategoryName,
                        Amount = template.Amount,
                        Description = template.Description,
                        ExpenseDate = targetDate,
                        Period = template.Period,
                        IsRecurring = false,
                        ParentExpenseId = template.Id,
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };

                    context.Expenses.Add(childExpense);
                    created++;
                }
            }

            if (created > 0)
            {
                await context.SaveChangesAsync(stoppingToken);
                _logger.LogInformation("RecurringExpenseGenerator: batch saved {Count} new expense(s).", created);
            }
        }

        private static List<DateTime> GetDatesToGenerate(Expense template, DateTime today)
        {
            List<DateTime> dates = [];
            DateTime startDate = template.ExpenseDate.Date;

            if (startDate > today)
                return dates;

            switch (template.Period)
            {
                case ExpensePeriod.Daily:
                    dates.Add(today);
                    break;

                case ExpensePeriod.Weekly:
                    if (today.DayOfWeek == startDate.DayOfWeek)
                        dates.Add(today);
                    break;

                case ExpensePeriod.Monthly:
                    int targetDay = startDate.Day;
                    int daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
                    int effectiveDay = Math.Min(targetDay, daysInMonth);
                    if (today.Day == effectiveDay)
                        dates.Add(today);
                    break;

                case ExpensePeriod.OneTime:
                    break;
            }

            return dates;
        }
    }
}
