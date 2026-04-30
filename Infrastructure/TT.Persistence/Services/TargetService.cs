using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class TargetService : ITargetService
    {
        private readonly AppDbContext _context;

        public TargetService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<TargetPageDto> GetTargetPageDataAsync(int tenantId, int month, int year)
        {
            // Date range for the month
            DateTime monthStart = new DateTime(year, month, 1);
            DateTime monthEnd = monthStart.AddMonths(1);

            // 1. Get all targets for this tenant/month/year
            List<MonthlyTarget> targets = await _context.MonthlyTargets
                .Where(t => t.TenantId == tenantId && t.Month == month && t.Year == year)
                .ToListAsync();

            // Store-wide target (StaffId == null)
            MonthlyTarget? storeTarget = targets.FirstOrDefault(t => t.StaffId == null);

            // 2. Get staff list with their staff numbers
            var staffMembers = await _context.Users
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.TenantRole,
                    StaffNumber = _context.StaffNumbers
                        .Where(sn => sn.StaffId == u.Id && sn.TenantId == tenantId)
                        .Select(sn => sn.Number)
                        .FirstOrDefault()
                })
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // 3. Get all sales for this month (store-wide actuals)
            var salesInMonth = await _context.Sales
                .Where(s => !s.IsCancelled && s.TenantId == tenantId && s.CreatedDate >= monthStart && s.CreatedDate < monthEnd)
                .Include(s => s.SaleItems)
                .ToListAsync();

            // 3b. Get paid repairs for this month (revenue recognition by payment date)
            var repairsInMonth = await _context.Repairs
                .Where(r => r.TenantId == tenantId
                    && r.PaymentStatus != PaymentStatus.Unpaid
                    && r.RepairStatus != RepairStatus.Cancelled
                    && (
                        (r.PaymentDate.HasValue && r.PaymentDate.Value >= monthStart && r.PaymentDate.Value < monthEnd) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate.HasValue && r.CompletedDate.Value >= monthStart && r.CompletedDate.Value < monthEnd)
                    ))
                .ToListAsync();

            // 4. Get staff assignments for these sales
            List<int> saleIds = salesInMonth.Select(s => s.Id).ToList();
            var assignments = await _context.SaleStaffAssignments
                .Where(a => a.TenantId == tenantId && saleIds.Contains(a.SaleId))
                .ToListAsync();

            var assignmentMap = assignments.ToDictionary(a => a.SaleId, a => a.StaffId);

            // 5. Calculate store-wide actuals
            StoreActualsDto storeActuals = new StoreActualsDto();
            foreach (Sale sale in salesInMonth)
            {
                storeActuals.Revenue += sale.GrandTotal;
                foreach (SaleItem item in sale.SaleItems)
                {
                    storeActuals.Profit += (item.UnitPrice - item.UnitCost) * item.Quantity;
                    if (item.ItemType == "Device")
                        storeActuals.DeviceSales += item.Quantity;
                    else
                        storeActuals.AccessorySales += item.Quantity;
                }
            }

            // 5b. Add completed repair actuals to store-wide totals
            foreach (Repair repair in repairsInMonth)
            {
                storeActuals.Revenue += repair.RepairPrice;
                storeActuals.Profit += repair.TotalProfit;
            }

            // 6. Build per-staff rows
            List<StaffTargetRowDto> staffRows = new();
            foreach (var staff in staffMembers)
            {
                MonthlyTarget? staffTarget = targets.FirstOrDefault(t => t.StaffId == staff.Id);

                // Calculate this staff's actuals from assigned sales
                decimal staffRevenue = 0;
                decimal staffProfit = 0;
                int staffDeviceSales = 0;
                int staffAccessorySales = 0;

                foreach (Sale sale in salesInMonth)
                {
                    if (assignmentMap.TryGetValue(sale.Id, out int assignedStaffId) && assignedStaffId == staff.Id)
                    {
                        staffRevenue += sale.GrandTotal;
                        foreach (SaleItem item in sale.SaleItems)
                        {
                            staffProfit += (item.UnitPrice - item.UnitCost) * item.Quantity;
                            if (item.ItemType == "Device")
                                staffDeviceSales += item.Quantity;
                            else
                                staffAccessorySales += item.Quantity;
                        }
                    }
                }

                // Note: Repairs are not staff-assigned, so repair revenue is only in store-wide totals

                staffRows.Add(new StaffTargetRowDto
                {
                    StaffId = staff.Id,
                    FullName = staff.FullName,
                    StaffNumber = staff.StaffNumber,
                    TenantRole = staff.TenantRole,
                    Target = staffTarget != null ? new MonthlyTargetDto
                    {
                        Id = staffTarget.Id,
                        StaffId = staffTarget.StaffId,
                        RevenueTarget = staffTarget.RevenueTarget,
                        ProfitTarget = staffTarget.ProfitTarget,
                        DeviceSalesTarget = staffTarget.DeviceSalesTarget,
                        AccessorySalesTarget = staffTarget.AccessorySalesTarget
                    } : null,
                    Revenue = staffRevenue,
                    Profit = staffProfit,
                    DeviceSales = staffDeviceSales,
                    AccessorySales = staffAccessorySales
                });
            }

            // Fetch previous month's store-wide target for auto-calc
            // Search backwards up to 12 months to find the most recent store-wide target
            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;
            MonthlyTarget? prevStoreTarget = null;
            int refMonth = prevMonth;
            int refYear = prevYear;

            for (int i = 0; i < 12; i++)
            {
                prevStoreTarget = await _context.MonthlyTargets
                    .FirstOrDefaultAsync(t => t.TenantId == tenantId
                        && t.Month == refMonth
                        && t.Year == refYear
                        && t.StaffId == null);

                if (prevStoreTarget != null)
                    break;

                // Move one month back
                if (refMonth == 1)
                {
                    refMonth = 12;
                    refYear--;
                }
                else
                {
                    refMonth--;
                }
            }

            return new TargetPageDto
            {
                Month = month,
                Year = year,
                StoreTarget = storeTarget != null ? new MonthlyTargetDto
                {
                    Id = storeTarget.Id,
                    StaffId = null,
                    RevenueTarget = storeTarget.RevenueTarget,
                    ProfitTarget = storeTarget.ProfitTarget,
                    DeviceSalesTarget = storeTarget.DeviceSalesTarget,
                    AccessorySalesTarget = storeTarget.AccessorySalesTarget,
                    PrimaryMetric = storeTarget.PrimaryMetric ?? "Gelir"
                } : null,
                PrevStoreTarget = prevStoreTarget != null ? new MonthlyTargetDto
                {
                    Id = prevStoreTarget.Id,
                    StaffId = null,
                    RevenueTarget = prevStoreTarget.RevenueTarget,
                    ProfitTarget = prevStoreTarget.ProfitTarget,
                    DeviceSalesTarget = prevStoreTarget.DeviceSalesTarget,
                    AccessorySalesTarget = prevStoreTarget.AccessorySalesTarget,
                    PrimaryMetric = prevStoreTarget.PrimaryMetric ?? "Gelir"
                } : null,
                PrevRefMonth = prevStoreTarget != null ? refMonth : prevMonth,
                PrevRefYear = prevStoreTarget != null ? refYear : prevYear,
                StaffRows = staffRows,
                Actuals = storeActuals,
                PrimaryMetric = storeTarget?.PrimaryMetric ?? "Gelir"
            };
        }

        public async Task SaveTargetAsync(int tenantId, SaveTargetRequestDto request)
        {
            MonthlyTarget? existing = await _context.MonthlyTargets
                .FirstOrDefaultAsync(t =>
                    t.TenantId == tenantId
                    && t.Month == request.Month
                    && t.Year == request.Year
                    && (request.StaffId.HasValue
                        ? t.StaffId == request.StaffId.Value
                        : t.StaffId == null));

            if (existing != null)
            {
                existing.RevenueTarget = request.RevenueTarget;
                existing.ProfitTarget = request.ProfitTarget;
                existing.DeviceSalesTarget = request.DeviceSalesTarget;
                existing.AccessorySalesTarget = request.AccessorySalesTarget;
                if (!request.StaffId.HasValue && request.PrimaryMetric != null)
                    existing.PrimaryMetric = request.PrimaryMetric;
                existing.UpdatedDate = DateTime.UtcNow;
                existing.Status = DataStatus.Updated;
            }
            else
            {
                MonthlyTarget target = new MonthlyTarget
                {
                    TenantId = tenantId,
                    Month = request.Month,
                    Year = request.Year,
                    StaffId = request.StaffId,
                    RevenueTarget = request.RevenueTarget,
                    ProfitTarget = request.ProfitTarget,
                    DeviceSalesTarget = request.DeviceSalesTarget,
                    AccessorySalesTarget = request.AccessorySalesTarget,
                    PrimaryMetric = !request.StaffId.HasValue ? (request.PrimaryMetric ?? "Gelir") : null,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };
                _context.MonthlyTargets.Add(target);
            }

            await _context.SaveChangesAsync();
        }

        public async Task<DailyTargetDto> GetDailyTargetDataAsync(int tenantId, DateTime today)
        {
            int month = today.Month;
            int year = today.Year;
            int daysInMonth = DateTime.DaysInMonth(year, month);
            int daysPassed = today.Day - 1; // days completed before today
            int remainingDays = daysInMonth - daysPassed; // includes today

            DateTime monthStart = new DateTime(year, month, 1);
            DateTime monthEnd = monthStart.AddMonths(1);
            DateTime todayStart = today.Date;
            DateTime todayEnd = todayStart.AddDays(1);

            // 1. Get all targets for this tenant/month/year
            List<MonthlyTarget> targets = await _context.MonthlyTargets
                .Where(t => t.TenantId == tenantId && t.Month == month && t.Year == year)
                .ToListAsync();

            MonthlyTarget? storeTarget = targets.FirstOrDefault(t => t.StaffId == null);
            string primaryMetric = storeTarget?.PrimaryMetric ?? "Gelir";

            // Get expenses for this month (for net profit calculation)
            decimal monthExpenses = 0;
            if (primaryMetric == "NetKar")
            {
                monthExpenses = await _context.Expenses
                    .Where(e => e.TenantId == tenantId && e.ExpenseDate >= monthStart && e.ExpenseDate < monthEnd)
                    .SumAsync(e => e.Amount);
            }

            // 2. Get staff members
            var staffMembers = await _context.Users
                .Where(u => u.TenantId == tenantId && u.Status != DataStatus.Passive)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.TenantRole,
                    StaffNumber = _context.StaffNumbers
                        .Where(sn => sn.StaffId == u.Id && sn.TenantId == tenantId)
                        .Select(sn => sn.Number)
                        .FirstOrDefault()
                })
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // 3. Get all sales from month start until today (for "actual to date" up to yesterday)
            var salesUpToYesterday = await _context.Sales
                .Where(s => !s.IsCancelled && s.TenantId == tenantId && s.CreatedDate >= monthStart && s.CreatedDate < todayStart)
                .Include(s => s.SaleItems)
                .ToListAsync();

            // 4. Get today's sales
            var salesToday = await _context.Sales
                .Where(s => !s.IsCancelled && s.TenantId == tenantId && s.CreatedDate >= todayStart && s.CreatedDate < todayEnd)
                .Include(s => s.SaleItems)
                .ToListAsync();

            // 4b. Get paid repairs — up to yesterday and today (revenue recognition by payment date)
            var repairsUpToYesterday = await _context.Repairs
                .Where(r => r.TenantId == tenantId
                    && r.PaymentStatus != PaymentStatus.Unpaid
                    && r.RepairStatus != RepairStatus.Cancelled
                    && (
                        (r.PaymentDate.HasValue && r.PaymentDate.Value >= monthStart && r.PaymentDate.Value < todayStart) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate.HasValue && r.CompletedDate.Value >= monthStart && r.CompletedDate.Value < todayStart)
                    ))
                .ToListAsync();

            var repairsToday = await _context.Repairs
                .Where(r => r.TenantId == tenantId
                    && r.PaymentStatus != PaymentStatus.Unpaid
                    && r.RepairStatus != RepairStatus.Cancelled
                    && (
                        (r.PaymentDate.HasValue && r.PaymentDate.Value >= todayStart && r.PaymentDate.Value < todayEnd) ||
                        (!r.PaymentDate.HasValue && r.CompletedDate.HasValue && r.CompletedDate.Value >= todayStart && r.CompletedDate.Value < todayEnd)
                    ))
                .ToListAsync();

            // 5. Get staff assignments for all relevant sales
            List<int> allSaleIds = salesUpToYesterday.Select(s => s.Id)
                .Concat(salesToday.Select(s => s.Id)).ToList();
            var assignments = await _context.SaleStaffAssignments
                .Where(a => a.TenantId == tenantId && allSaleIds.Contains(a.SaleId))
                .ToListAsync();
            var assignmentMap = assignments.ToDictionary(a => a.SaleId, a => a.StaffId);

            // Helper: aggregate sales for a staff member from a list of sales
            (decimal revenue, decimal cost, int devices, int accessories) Aggregate(List<Sale> sales, int? staffId)
            {
                decimal rev = 0;
                decimal cst = 0;
                int dev = 0;
                int acc = 0;
                foreach (Sale sale in sales)
                {
                    if (staffId.HasValue)
                    {
                        if (!assignmentMap.TryGetValue(sale.Id, out int assigned) || assigned != staffId.Value)
                            continue;
                    }
                    rev += sale.GrandTotal;
                    foreach (SaleItem item in sale.SaleItems)
                    {
                        cst += item.UnitCost * item.Quantity;
                        if (item.ItemType == "Device")
                            dev += item.Quantity;
                        else
                            acc += item.Quantity;
                    }
                }
                return (rev, cst, dev, acc);
            }

            // Helper: compute daily target metrics
            DailyTargetMetricsDto ComputeMetrics(MonthlyTarget? target,
                decimal actualToDateRevenue, decimal actualToDateCost, int actualToDateDevices, int actualToDateAccessories,
                decimal todayRevenue, decimal todayCost, int todayDevices, int todayAccessories,
                decimal expensesShare)
            {
                if (target == null)
                {
                    return new DailyTargetMetricsDto
                    {
                        HasTarget = false,
                        RevenueTodayActual = todayRevenue,
                        NetProfitTodayActual = todayRevenue - todayCost - expensesShare,
                        DeviceTodayActual = todayDevices,
                        AccessoryTodayActual = todayAccessories
                    };
                }

                decimal revTodayTarget = remainingDays > 0
                    ? (target.RevenueTarget - actualToDateRevenue) / remainingDays
                    : 0;
                if (revTodayTarget < 0) revTodayTarget = 0;

                // Net profit daily target: (ProfitTarget - netProfitToDate) / remainingDays
                decimal netProfitToDate = actualToDateRevenue - actualToDateCost - expensesShare * daysPassed;
                decimal netProfitTodayTarget = remainingDays > 0 && target.ProfitTarget > 0
                    ? (target.ProfitTarget - netProfitToDate) / remainingDays
                    : 0;
                if (netProfitTodayTarget < 0) netProfitTodayTarget = 0;
                decimal netProfitTodayActual = todayRevenue - todayCost - expensesShare;

                decimal devTodayTargetRaw = remainingDays > 0
                    ? (decimal)(target.DeviceSalesTarget - actualToDateDevices) / remainingDays
                    : 0;
                int devTodayTarget = devTodayTargetRaw < 0 ? 0 : (int)Math.Ceiling(devTodayTargetRaw);

                decimal accTodayTargetRaw = remainingDays > 0
                    ? (decimal)(target.AccessorySalesTarget - actualToDateAccessories) / remainingDays
                    : 0;
                int accTodayTarget = accTodayTargetRaw < 0 ? 0 : (int)Math.Ceiling(accTodayTargetRaw);

                return new DailyTargetMetricsDto
                {
                    HasTarget = true,
                    RevenueTodayTarget = Math.Round(revTodayTarget, 2),
                    RevenueTodayActual = todayRevenue,
                    RevenueDiff = todayRevenue - Math.Round(revTodayTarget, 2),
                    NetProfitTodayTarget = Math.Round(netProfitTodayTarget, 2),
                    NetProfitTodayActual = Math.Round(netProfitTodayActual, 2),
                    NetProfitDiff = Math.Round(netProfitTodayActual - netProfitTodayTarget, 2),
                    DeviceTodayTarget = devTodayTarget,
                    DeviceTodayActual = todayDevices,
                    DeviceDiff = todayDevices - devTodayTarget,
                    AccessoryTodayTarget = accTodayTarget,
                    AccessoryTodayActual = todayAccessories,
                    AccessoryDiff = todayAccessories - accTodayTarget
                };
            }

            // Daily expense share = total month expenses / days in month
            decimal dailyExpenseShare = daysInMonth > 0 ? monthExpenses / daysInMonth : 0;

            // 5b. Aggregate completed repair revenue and cost
            decimal repairAtdRevenue = repairsUpToYesterday.Sum(r => r.RepairPrice);
            decimal repairAtdCost = repairsUpToYesterday.Sum(r => r.TotalCost);
            decimal repairTodRevenue = repairsToday.Sum(r => r.RepairPrice);
            decimal repairTodCost = repairsToday.Sum(r => r.TotalCost);

            // 6. Build per-staff rows
            var staffRows = new List<StaffDailyTargetRowDto>();
            foreach (var staff in staffMembers)
            {
                MonthlyTarget? staffTarget = targets.FirstOrDefault(t => t.StaffId == staff.Id);
                var (atdRev, atdCost, atdDev, atdAcc) = Aggregate(salesUpToYesterday, staff.Id);
                var (todRev, todCost, todDev, todAcc) = Aggregate(salesToday, staff.Id);

                // Only include staff who have a target or made sales today
                bool hasSalesToday = todRev > 0 || todDev > 0 || todAcc > 0;
                if (staffTarget == null && !hasSalesToday)
                    continue;

                staffRows.Add(new StaffDailyTargetRowDto
                {
                    StaffId = staff.Id,
                    FullName = staff.FullName,
                    StaffNumber = staff.StaffNumber,
                    TenantRole = staff.TenantRole,
                    HasTarget = staffTarget != null,
                    Metrics = ComputeMetrics(staffTarget, atdRev, atdCost, atdDev, atdAcc, todRev, todCost, todDev, todAcc, dailyExpenseShare)
                });
            }

            // 7. Store-wide summary (sales + completed repairs)
            var (storeAtdRev, storeAtdCost, storeAtdDev, storeAtdAcc) = Aggregate(salesUpToYesterday, null);
            var (storeTodRev, storeTodCost, storeTodDev, storeTodAcc) = Aggregate(salesToday, null);

            var storeSummary = ComputeMetrics(storeTarget,
                storeAtdRev + repairAtdRevenue, storeAtdCost + repairAtdCost, storeAtdDev, storeAtdAcc,
                storeTodRev + repairTodRevenue, storeTodCost + repairTodCost, storeTodDev, storeTodAcc, dailyExpenseShare);

            return new DailyTargetDto
            {
                StaffRows = staffRows,
                StoreSummary = storeSummary,
                PrimaryMetric = primaryMetric
            };
        }
    }
}
