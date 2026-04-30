using Microsoft.EntityFrameworkCore;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class OwnerDashboardService : IOwnerDashboardService
    {
        private readonly AppDbContext _context;

        public OwnerDashboardService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<OwnerDashboardDto?> GetOwnerDashboardAsync(int tenantOwnerId)
        {
            var owner = await _context.TenantOwners
                .Include(o => o.Tenants)
                .FirstOrDefaultAsync(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive);

            if (owner == null) return null;

            var tenantIds = owner.Tenants
                .Where(t => t.Status != DataStatus.Passive)
                .Select(t => t.Id)
                .ToList();

            if (tenantIds.Count == 0) return null;

            DateTime todayStart = TTDateTime.Today;
            DateTime thisMonthStart = new DateTime(todayStart.Year, todayStart.Month, 1, 0, 0, 0);
            int daysInMonth = DateTime.DaysInMonth(todayStart.Year, todayStart.Month);

            var dto = new OwnerDashboardDto();
            var branchColors = new[] { "#6366f1", "#10b981", "#f59e0b", "#ef4444", "#8b5cf6", "#06b6d4", "#ec4899", "#84cc16" };

            // Chart labels: days of the current month up to today
            int maxDay = todayStart.Day;
            for (int d = 1; d <= maxDay; d++)
                dto.ChartLabels.Add(d.ToString());

            int colorIndex = 0;
            foreach (var tenantId in tenantIds)
            {
                string color = branchColors[colorIndex % branchColors.Length];
                colorIndex++;

                var tenant = owner.Tenants.First(t => t.Id == tenantId);

                // Active repairs
                int activeRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenantId
                        && r.Status != DataStatus.Passive
                        && (r.RepairStatus == RepairStatus.Pending || r.RepairStatus == RepairStatus.BeingRepaired));

                // Low stock: parts + accessories
                int lowStockParts = await _context.Parts
                    .IgnoreQueryFilters()
                    .CountAsync(p => p.TenantId == tenantId
                        && p.Status != DataStatus.Passive
                        && p.MinStockLevel >= 0
                        && ((p.MinStockLevel > 0 && p.StockQuantity <= p.MinStockLevel) || p.StockQuantity == 0));

                int lowStockAccessories = await _context.Accessories
                    .IgnoreQueryFilters()
                    .CountAsync(a => a.TenantId == tenantId
                        && a.Status != DataStatus.Passive
                        && a.MinStockLevel >= 0
                        && ((a.MinStockLevel > 0 && a.StockQuantity <= a.MinStockLevel) || a.StockQuantity == 0));

                int lowStock = lowStockParts + lowStockAccessories;

                // Daily revenue: repairs paid today + sales today
                decimal dailyRepairRevenue = await _context.Repairs
                    .IgnoreQueryFilters()
                    .Where(r => r.TenantId == tenantId
                        && r.Status != DataStatus.Passive
                        && r.PaymentStatus != PaymentStatus.Unpaid
                        && r.RepairStatus != RepairStatus.Cancelled
                        && ((r.PaymentDate.HasValue && r.PaymentDate >= todayStart)
                            || (!r.PaymentDate.HasValue && r.CompletedDate >= todayStart)))
                    .SumAsync(r => (decimal?) r.RepairPrice) ?? 0;

                decimal dailySalesRevenue = await _context.Sales
                    .IgnoreQueryFilters()
                    .Where(s => s.TenantId == tenantId
                        && s.Status != DataStatus.Passive
                        && !s.IsCancelled
                        && s.CreatedDate >= todayStart)
                    .SumAsync(s => (decimal?)s.GrandTotal) ?? 0;

                decimal dailyRevenue = dailyRepairRevenue + dailySalesRevenue;

                // Upcoming payments: deferred purchases not yet paid, due this month
                DateTime monthEnd = thisMonthStart.AddMonths(1);
                decimal upcomingPayments = await _context.Purchases
                    .IgnoreQueryFilters()
                    .Where(p => p.TenantId == tenantId
                        && p.Status != DataStatus.Passive
                        && p.IsDeferred
                        && !p.IsPaid
                        && p.DueDate.HasValue
                        && p.DueDate >= thisMonthStart
                        && p.DueDate < monthEnd)
                    .SumAsync(p => (decimal?)p.TotalAmount) ?? 0;

                dto.Branches.Add(new OwnerBranchDto
                {
                    TenantId = tenantId,
                    CompanyName = tenant.CompanyName,
                    ActiveRepairsCount = activeRepairs,
                    LowStockCount = lowStock,
                    DailyRevenue = dailyRevenue,
                    UpcomingPaymentsTotal = upcomingPayments,
                    ManagerCanViewProfit = tenant.ManagerCanViewProfit
                });

                // Monthly chart data: daily revenues for each day up to today
                var dailyRevenues = new List<decimal>();
                for (int d = 1; d <= maxDay; d++)
                {
                    DateTime dayStart = new DateTime(todayStart.Year, todayStart.Month, d, 0, 0, 0);
                    DateTime dayEnd = dayStart.AddDays(1);

                    decimal dayRepairRev = await _context.Repairs
                        .IgnoreQueryFilters()
                        .Where(r => r.TenantId == tenantId
                            && r.Status != DataStatus.Passive
                            && r.PaymentStatus != PaymentStatus.Unpaid
                            && r.RepairStatus != RepairStatus.Cancelled
                            && ((r.PaymentDate.HasValue && r.PaymentDate >= dayStart && r.PaymentDate < dayEnd)
                                || (!r.PaymentDate.HasValue && r.CompletedDate >= dayStart && r.CompletedDate < dayEnd)))
                        .SumAsync(r => (decimal?) r.RepairPrice) ?? 0;

                    decimal daySalesRev = await _context.Sales
                        .IgnoreQueryFilters()
                        .Where(s => s.TenantId == tenantId
                            && s.Status != DataStatus.Passive
                            && !s.IsCancelled
                            && s.CreatedDate >= dayStart && s.CreatedDate < dayEnd)
                        .SumAsync(s => (decimal?)s.GrandTotal) ?? 0;

                    dailyRevenues.Add(dayRepairRev + daySalesRev);
                }

                dto.BranchChartData.Add(new OwnerBranchChartDto
                {
                    CompanyName = tenant.CompanyName,
                    DailyRevenues = dailyRevenues
                });
            }

            // Consolidated totals
            dto.TotalActiveRepairs = dto.Branches.Sum(b => b.ActiveRepairsCount);
            dto.TotalLowStock = dto.Branches.Sum(b => b.LowStockCount);
            dto.TotalDailyRevenue = dto.Branches.Sum(b => b.DailyRevenue);
            dto.TotalUpcomingPayments = dto.Branches.Sum(b => b.UpcomingPaymentsTotal);

            return dto;
        }

        public async Task<bool> ValidateOwnerTenantAsync(int tenantOwnerId, int tenantId)
        {
            return await _context.Tenants
                .IgnoreQueryFilters()
                .AnyAsync(t => t.Id == tenantId
                    && t.TenantOwnerId == tenantOwnerId
                    && t.Status != DataStatus.Passive);
        }

        public async Task<OwnerRevenueExpenseReportDto?> GetRevenueExpenseReportAsync(int tenantOwnerId, DateTime startDate, DateTime endDate)
        {
            var owner = await _context.TenantOwners
                .Include(o => o.Tenants)
                .FirstOrDefaultAsync(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive);

            if (owner == null) return null;

            var tenants = owner.Tenants
                .Where(t => t.Status != DataStatus.Passive)
                .ToList();

            if (tenants.Count == 0) return null;

            var dto = new OwnerRevenueExpenseReportDto
            {
                StartDate = startDate,
                EndDate = endDate
            };

            foreach (var tenant in tenants)
            {
                var branchData = await CalculateBranchFinancialsAsync(tenant.Id, startDate, endDate);

                decimal netProfit = branchData.GrandTotalRevenue - branchData.GrandTotalCost
                                  - branchData.TotalExpenses - branchData.TotalVatCommission;
                decimal profitMargin = branchData.GrandTotalRevenue > 0
                    ? (netProfit / branchData.GrandTotalRevenue) * 100 : 0;

                dto.Branches.Add(new OwnerBranchRevenueExpenseDto
                {
                    TenantId = tenant.Id,
                    CompanyName = tenant.CompanyName,
                    Revenue = branchData.GrandTotalRevenue,
                    Expense = branchData.GrandTotalCost + branchData.TotalExpenses + branchData.TotalVatCommission,
                    NetProfit = netProfit,
                    ProfitMargin = Math.Round(profitMargin, 1)
                });
            }

            dto.TotalRevenue = dto.Branches.Sum(b => b.Revenue);
            dto.TotalExpense = dto.Branches.Sum(b => b.Expense);
            dto.TotalNetProfit = dto.TotalRevenue - dto.TotalExpense;
            dto.TotalProfitMargin = dto.TotalRevenue > 0
                ? Math.Round((dto.TotalNetProfit / dto.TotalRevenue) * 100, 1)
                : 0;

            return dto;
        }

        public async Task<OwnerBranchComparisonReportDto?> GetBranchComparisonReportAsync(int tenantOwnerId, int year, int month, List<int>? selectedTenantIds = null)
        {
            var owner = await _context.TenantOwners
                .Include(o => o.Tenants)
                .FirstOrDefaultAsync(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive);

            if (owner == null) return null;

            var allTenants = owner.Tenants
                .Where(t => t.Status != DataStatus.Passive)
                .ToList();

            if (allTenants.Count == 0) return null;

            DateTime monthStart = new DateTime(year, month, 1, 0, 0, 0);
            DateTime monthEnd = monthStart.AddMonths(1);
            DateTime prevMonthStart = monthStart.AddMonths(-1);

            var dto = new OwnerBranchComparisonReportDto
            {
                Year = year,
                Month = month,
                MonthName = monthStart.ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                AllBranches = allTenants.Select(t => new OwnerBranchOptionDto { TenantId = t.Id, CompanyName = t.CompanyName }).ToList(),
                SelectedTenantIds = selectedTenantIds ?? new List<int>()
            };

            // If no specific branches selected, show all
            var tenants = (selectedTenantIds != null && selectedTenantIds.Count > 0)
                ? allTenants.Where(t => selectedTenantIds.Contains(t.Id)).ToList()
                : allTenants;

            foreach (var tenant in tenants)
            {
                int activeRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd
                        && (r.RepairStatus == RepairStatus.Pending || r.RepairStatus == RepairStatus.BeingRepaired));

                int completedRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd
                        && (r.RepairStatus == RepairStatus.Repaired || r.RepairStatus == RepairStatus.Delivered));

                var branchData = await CalculateBranchFinancialsAsync(tenant.Id, monthStart, monthEnd);

                decimal netProfit = branchData.GrandTotalRevenue - branchData.GrandTotalCost
                                  - branchData.TotalExpenses - branchData.TotalVatCommission;

                int lowStockParts = await _context.Parts
                    .IgnoreQueryFilters()
                    .CountAsync(p => p.TenantId == tenant.Id
                        && p.Status != DataStatus.Passive
                        && p.MinStockLevel >= 0
                        && ((p.MinStockLevel > 0 && p.StockQuantity <= p.MinStockLevel) || p.StockQuantity == 0));

                int lowStockAccessories = await _context.Accessories
                    .IgnoreQueryFilters()
                    .CountAsync(a => a.TenantId == tenant.Id
                        && a.Status != DataStatus.Passive
                        && a.MinStockLevel >= 0
                        && ((a.MinStockLevel > 0 && a.StockQuantity <= a.MinStockLevel) || a.StockQuantity == 0));

                int staffCount = await _context.Users
                    .IgnoreQueryFilters()
                    .CountAsync(u => u.TenantId == tenant.Id
                        && u.Status != DataStatus.Passive);

                // --- Previous month trend ---
                var prevBranchData = await CalculateBranchFinancialsAsync(tenant.Id, prevMonthStart, monthStart);
                decimal prevNetProfit = prevBranchData.GrandTotalRevenue - prevBranchData.GrandTotalCost
                                      - prevBranchData.TotalExpenses - prevBranchData.TotalVatCommission;
                int prevCompletedRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= prevMonthStart && r.CreatedDate < monthStart
                        && (r.RepairStatus == RepairStatus.Repaired || r.RepairStatus == RepairStatus.Delivered));

                // --- Repair performance ---
                var deliveredRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .Where(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd
                        && r.RepairStatus == RepairStatus.Delivered
                        && r.DeliveredDate.HasValue)
                    .Select(r => new { r.CreatedDate, r.DeliveredDate })
                    .ToListAsync();

                decimal avgRepairDays = deliveredRepairs.Count > 0
                    ? Math.Round((decimal)deliveredRepairs.Average(r => (r.DeliveredDate!.Value - r.CreatedDate).TotalDays), 1)
                    : 0;

                int totalRepairsInMonth = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd);

                int cancelledRepairs = await _context.Repairs
                    .IgnoreQueryFilters()
                    .CountAsync(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd
                        && r.RepairStatus == RepairStatus.Cancelled);

                decimal cancellationRate = totalRepairsInMonth > 0
                    ? Math.Round((decimal)cancelledRepairs / totalRepairsInMonth * 100, 1)
                    : 0;

                // --- Customer metrics ---
                // Tamir ve satış müşterilerini birleştirerek tekil müşteri sayısı hesapla
                var repairCustomerIds = await _context.Repairs
                    .IgnoreQueryFilters()
                    .Where(r => r.TenantId == tenant.Id
                        && r.Status != DataStatus.Passive
                        && r.CreatedDate >= monthStart && r.CreatedDate < monthEnd
                        && r.RepairStatus != RepairStatus.Cancelled)
                    .Select(r => r.CustomerId)
                    .Distinct()
                    .ToListAsync();

                var saleCustomerIds = await _context.Sales
                    .IgnoreQueryFilters()
                    .Where(s => s.TenantId == tenant.Id
                        && s.Status != DataStatus.Passive
                        && !s.IsCancelled
                        && s.CreatedDate >= monthStart && s.CreatedDate < monthEnd
                        && s.CustomerId.HasValue)
                    .Select(s => s.CustomerId!.Value)
                    .Distinct()
                    .ToListAsync();

                // Union ile aynı müşterinin çift sayılmasını engelle
                HashSet<int> allCustomerIds = new(repairCustomerIds);
                foreach (var cid in saleCustomerIds) allCustomerIds.Add(cid);
                int totalDistinctCustomers = allCustomerIds.Count;
                decimal avgRevenuePerCustomer = totalDistinctCustomers > 0
                    ? Math.Round(branchData.GrandTotalRevenue / totalDistinctCustomers, 0)
                    : 0;

                // --- Staff metrics ---
                decimal revenuePerStaff = staffCount > 0
                    ? Math.Round(branchData.GrandTotalRevenue / staffCount, 0)
                    : 0;

                string? topSellingStaffName = null;
                var topStaff = await _context.SaleStaffAssignments
                    .IgnoreQueryFilters()
                    .Where(sa => sa.TenantId == tenant.Id
                        && sa.Status != DataStatus.Passive
                        && sa.Sale.CreatedDate >= monthStart && sa.Sale.CreatedDate < monthEnd
                        && !sa.Sale.IsCancelled && sa.Sale.Status != DataStatus.Passive)
                    .GroupBy(sa => sa.StaffId)
                    .Select(g => new { StaffId = g.Key, Total = g.Sum(x => x.Sale.GrandTotal) })
                    .OrderByDescending(g => g.Total)
                    .FirstOrDefaultAsync();

                if (topStaff != null)
                {
                    topSellingStaffName = await _context.Users
                        .IgnoreQueryFilters()
                        .Where(u => u.Id == topStaff.StaffId)
                        .Select(u => u.FullName)
                        .FirstOrDefaultAsync();
                }

                // --- Stock metrics ---
                int totalPartSKU = await _context.Parts
                    .IgnoreQueryFilters()
                    .CountAsync(p => p.TenantId == tenant.Id && p.Status != DataStatus.Passive);

                int totalAccSKU = await _context.Accessories
                    .IgnoreQueryFilters()
                    .CountAsync(a => a.TenantId == tenant.Id && a.Status != DataStatus.Passive);

                int totalSKU = totalPartSKU + totalAccSKU;
                int criticalStock = lowStockParts + lowStockAccessories;
                decimal criticalStockRate = totalSKU > 0
                    ? Math.Round((decimal)criticalStock / totalSKU * 100, 1)
                    : 0;

                int totalUnitsSold = branchData.DeviceSalesCount + branchData.AccessorySalesCount;
                decimal avgPartStock = totalPartSKU > 0
                    ? await _context.Parts.IgnoreQueryFilters()
                        .Where(p => p.TenantId == tenant.Id && p.Status != DataStatus.Passive)
                        .AverageAsync(p => (decimal?)p.StockQuantity) ?? 0
                    : 0;
                decimal avgAccStock = totalAccSKU > 0
                    ? await _context.Accessories.IgnoreQueryFilters()
                        .Where(a => a.TenantId == tenant.Id && a.Status != DataStatus.Passive)
                        .AverageAsync(a => (decimal?)a.StockQuantity) ?? 0
                    : 0;
                decimal avgStock = (totalPartSKU + totalAccSKU) > 0
                    ? (avgPartStock * totalPartSKU + avgAccStock * totalAccSKU) / (totalPartSKU + totalAccSKU)
                    : 0;
                decimal stockTurnoverRate = avgStock > 0
                    ? Math.Round(totalUnitsSold / avgStock, 2)
                    : 0;

                dto.Branches.Add(new OwnerBranchComparisonDto
                {
                    TenantId = tenant.Id,
                    CompanyName = tenant.CompanyName,
                    ActiveRepairs = activeRepairs,
                    CompletedRepairs = completedRepairs,
                    TotalSalesRevenue = branchData.GrandTotalRevenue,
                    TotalExpense = branchData.GrandTotalCost + branchData.TotalExpenses + branchData.TotalVatCommission,
                    NetProfit = netProfit,
                    LowStockCount = lowStockParts + lowStockAccessories,

                    DeviceRevenue = branchData.DeviceRevenue,
                    DeviceSalesCount = branchData.DeviceSalesCount,
                    DeviceProfit = branchData.DeviceRevenue - branchData.DeviceCost,

                    AccessoryRevenue = branchData.AccessoryRevenue,
                    AccessorySalesCount = branchData.AccessorySalesCount,
                    AccessoryProfit = branchData.AccessoryRevenue - branchData.AccessoryCost,

                    RepairRevenue = branchData.RepairRevenue,
                    RepairCount = branchData.RepairCount,
                    RepairProfit = branchData.RepairRevenue - branchData.RepairCost,

                    TotalExpenses = branchData.TotalExpenses,
                    TotalSMM = branchData.GrandTotalCost,
                    StaffCount = staffCount,

                    PrevMonthRevenue = prevBranchData.GrandTotalRevenue,
                    PrevMonthNetProfit = prevNetProfit,
                    PrevMonthCompletedRepairs = prevCompletedRepairs,

                    AverageRepairDays = avgRepairDays,
                    RepairCancellationRate = cancellationRate,

                    AverageRevenuePerCustomer = avgRevenuePerCustomer,

                    RevenuePerStaff = revenuePerStaff,
                    TopSellingStaffName = topSellingStaffName,

                    CriticalStockRate = criticalStockRate,
                    StockTurnoverRate = stockTurnoverRate
                });
            }

            // Determine best branch by profit
            if (dto.Branches.Count > 0)
            {
                var best = dto.Branches.OrderByDescending(b => b.NetProfit).First();
                dto.BestBranchTenantId = best.TenantId;
            }

            return dto;
        }

        /// <summary>
        /// Calculates financial data for a branch matching the /Report/Sales logic exactly.
        /// Revenue = RepairPrice + Device SalePrice + Accessory SalePrice (base prices, no VAT/Commission)
        /// Cost = Part cost + Device (PurchasePrice + AdditionalCost) + Accessory PurchasePrice
        /// Expenses = Expense module amounts
        /// VatCommission = repair VAT/Commission + proportional sale VAT/Commission
        /// Net Profit = Revenue - Cost - Expenses - VatCommission
        /// </summary>
        private async Task<BranchFinancials> CalculateBranchFinancialsAsync(int tenantId, DateTime startDate, DateTime endDate)
        {
            // 1. Completed repairs (Repaired/Delivered with CompletedDate in range)
            var completedRepairs = await _context.Repairs
                .IgnoreQueryFilters()
                .Where(r => r.TenantId == tenantId
                    && r.Status != DataStatus.Passive
                    && (r.RepairStatus == RepairStatus.Repaired || r.RepairStatus == RepairStatus.Delivered)
                    && ((r.CompletedDate.HasValue && r.CompletedDate.Value >= startDate && r.CompletedDate.Value < endDate)
                        || (!r.CompletedDate.HasValue && r.CreatedDate >= startDate && r.CreatedDate < endDate)))
                .ToListAsync();

            decimal repairRevenue = completedRepairs.Sum(r => r.RepairPrice);
            decimal repairVat = completedRepairs.Sum(r => r.VatAmount);
            decimal repairCommission = completedRepairs.Sum(r => r.CommissionAmount);

            // Part cost for completed repairs
            var completedRepairIds = completedRepairs.Select(r => r.Id).ToList();
            decimal partCost = completedRepairIds.Count > 0
                ? await _context.RepairItems
                    .IgnoreQueryFilters()
                    .Where(ri => completedRepairIds.Contains(ri.RepairId) && ri.Status != DataStatus.Passive)
                    .SumAsync(ri => (decimal?)(ri.Quantity * ri.UnitPurchasePrice)) ?? 0
                : 0;

            // 2. Sales from Sale table (non-cancelled, in date range)
            var sales = await _context.Sales
                .IgnoreQueryFilters()
                .Include(s => s.SaleItems)
                .Where(s => s.TenantId == tenantId
                    && s.Status != DataStatus.Passive
                    && !s.IsCancelled
                    && s.CreatedDate >= startDate && s.CreatedDate < endDate)
                .ToListAsync();

            decimal deviceSaleRevenue = 0;
            decimal deviceSaleCost = 0;
            decimal accessorySaleRevenue = 0;
            decimal accessorySaleCost = 0;
            decimal deviceSaleVat = 0;
            decimal deviceSaleCommission = 0;
            decimal accessorySaleVat = 0;
            decimal accessorySaleCommission = 0;
            int deviceSaleCount = 0;
            int accessorySaleCount = 0;
            var deviceIdsInSales = new HashSet<int>();

            foreach (var sale in sales)
            {
                decimal devSubTotal = 0;
                decimal accSubTotal = 0;

                foreach (var si in sale.SaleItems.Where(si => si.Status != DataStatus.Passive))
                {
                    if (si.ItemType == "Device")
                    {
                        deviceSaleRevenue += si.UnitPrice * si.Quantity;
                        deviceSaleCost += si.UnitCost * si.Quantity;
                        devSubTotal += si.UnitPrice * si.Quantity;
                        deviceSaleCount += si.Quantity;
                        deviceIdsInSales.Add(si.ItemId);

                        // AdditionalCost from Device entity
                        var device = await _context.Devices
                            .IgnoreQueryFilters()
                            .Where(d => d.Id == si.ItemId)
                            .Select(d => new { d.AdditionalCost })
                            .FirstOrDefaultAsync();
                        if (device != null)
                            deviceSaleCost += device.AdditionalCost;
                    }
                    else if (si.ItemType == "Accessory")
                    {
                        accessorySaleRevenue += si.UnitPrice * si.Quantity;
                        accessorySaleCost += si.UnitCost * si.Quantity;
                        accSubTotal += si.UnitPrice * si.Quantity;
                        accessorySaleCount += si.Quantity;
                    }
                }

                // Proportional VAT & Commission per sale
                if (sale.SubTotal > 0)
                {
                    decimal devRatio = devSubTotal / sale.SubTotal;
                    deviceSaleVat += Math.Round(sale.VatAmount * devRatio, 2);
                    deviceSaleCommission += Math.Round(sale.CommissionAmount * devRatio, 2);

                    decimal accRatio = accSubTotal / sale.SubTotal;
                    accessorySaleVat += Math.Round(sale.VatAmount * accRatio, 2);
                    accessorySaleCommission += Math.Round(sale.CommissionAmount * accRatio, 2);
                }
            }

            // 3. Legacy device sales (from Device entity, not through Sale table)
            var legacyDevices = await _context.Devices
                .IgnoreQueryFilters()
                .Where(d => d.TenantId == tenantId
                    && d.Status != DataStatus.Passive
                    && d.IsSold
                    && d.SoldDate.HasValue
                    && d.SoldDate.Value >= startDate && d.SoldDate.Value < endDate
                    && !deviceIdsInSales.Contains(d.Id))
                .ToListAsync();

            decimal legacyDeviceRevenue = legacyDevices.Sum(d => d.SalePrice);
            decimal legacyDeviceCost = legacyDevices.Sum(d => d.PurchasePrice + d.AdditionalCost);
            decimal legacyDeviceVat = legacyDevices.Sum(d => d.VatAmount);
            decimal legacyDeviceCommission = legacyDevices.Sum(d => d.CommissionAmount);

            // 3b. Legacy accessory sales (from Accessory entity, not through Sale table)
            var accIdsInSales = sales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory").Select(si => si.ItemId))
                .ToHashSet();

            var legacyAccessories = await _context.Accessories
                .IgnoreQueryFilters()
                .Where(a => a.TenantId == tenantId
                    && a.Status != DataStatus.Passive
                    && a.TotalSoldQuantity > 0
                    && ((a.LastSoldDate.HasValue && a.LastSoldDate.Value >= startDate && a.LastSoldDate.Value < endDate)
                        || (!a.LastSoldDate.HasValue && a.CreatedDate >= startDate && a.CreatedDate < endDate))
                    && !accIdsInSales.Contains(a.Id))
                .ToListAsync();

            // TotalSoldRevenue kullan — SalePrice zaman içinde değişmiş olabilir
            decimal legacyAccessoryRevenue = legacyAccessories.Sum(a => a.TotalSoldRevenue);
            decimal legacyAccessoryCost = legacyAccessories.Sum(a => a.TotalSoldQuantity * a.PurchasePrice);

            // 4. Expenses (Expense module)
            decimal totalExpenses = await _context.Expenses
                .IgnoreQueryFilters()
                .Where(e => e.TenantId == tenantId
                    && e.Status != DataStatus.Passive
                    && e.ExpenseDate >= startDate && e.ExpenseDate < endDate)
                .SumAsync(e => (decimal?)e.Amount) ?? 0;

            // Aggregate
            decimal grandTotalRevenue = repairRevenue
                + deviceSaleRevenue + legacyDeviceRevenue
                + accessorySaleRevenue + legacyAccessoryRevenue;

            decimal grandTotalCost = partCost
                + deviceSaleCost + legacyDeviceCost
                + accessorySaleCost + legacyAccessoryCost;

            decimal totalVat = repairVat + deviceSaleVat + legacyDeviceVat + accessorySaleVat;
            decimal totalCommission = repairCommission + deviceSaleCommission + legacyDeviceCommission + accessorySaleCommission;

            return new BranchFinancials
            {
                GrandTotalRevenue = grandTotalRevenue,
                GrandTotalCost = grandTotalCost,
                TotalExpenses = totalExpenses,
                TotalVatCommission = totalVat + totalCommission,

                RepairRevenue = repairRevenue,
                RepairCost = partCost,
                RepairCount = completedRepairs.Count,

                DeviceRevenue = deviceSaleRevenue + legacyDeviceRevenue,
                DeviceCost = deviceSaleCost + legacyDeviceCost,
                DeviceSalesCount = deviceSaleCount + legacyDevices.Count,

                AccessoryRevenue = accessorySaleRevenue + legacyAccessoryRevenue,
                AccessoryCost = accessorySaleCost + legacyAccessoryCost,
                AccessorySalesCount = accessorySaleCount + legacyAccessories.Sum(a => a.TotalSoldQuantity)
            };
        }

        private class BranchFinancials
        {
            public decimal GrandTotalRevenue { get; set; }
            public decimal GrandTotalCost { get; set; }
            public decimal TotalExpenses { get; set; }
            public decimal TotalVatCommission { get; set; }

            public decimal RepairRevenue { get; set; }
            public decimal RepairCost { get; set; }
            public int RepairCount { get; set; }

            public decimal DeviceRevenue { get; set; }
            public decimal DeviceCost { get; set; }
            public int DeviceSalesCount { get; set; }

            public decimal AccessoryRevenue { get; set; }
            public decimal AccessoryCost { get; set; }
            public int AccessorySalesCount { get; set; }
        }

        public async Task<OwnerTargetDistributionDto?> GetTargetDistributionAsync(int tenantOwnerId, int year, int month)
        {
            var owner = await _context.TenantOwners
                .Include(o => o.Tenants)
                .FirstOrDefaultAsync(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive);

            if (owner == null) return null;

            var tenants = owner.Tenants
                .Where(t => t.Status != DataStatus.Passive)
                .ToList();

            if (tenants.Count == 0) return null;

            DateTime monthStart = new DateTime(year, month, 1, 0, 0, 0);
            int todayDay = TTDateTime.Now.Day;
            bool isCurrentMonth = TTDateTime.Now.Year == year && TTDateTime.Now.Month == month;
            bool isLocked = isCurrentMonth && todayDay > 5;

            // Previous month for auto-copy
            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;

            var dto = new OwnerTargetDistributionDto
            {
                Year = year,
                Month = month,
                MonthName = monthStart.ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                IsLocked = isLocked,
                TodayDay = isCurrentMonth ? todayDay : 0
            };

            foreach (var tenant in tenants)
            {
                // Get existing store-wide target (StaffId == null)
                var target = await _context.MonthlyTargets
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(t => t.TenantId == tenant.Id
                        && t.Month == month && t.Year == year
                        && t.StaffId == null
                        && t.Status != DataStatus.Passive);

                // Auto-copy from previous month if no target exists and entry window has passed
                if (target == null && isLocked)
                {
                    var prevTarget = await _context.MonthlyTargets
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(t => t.TenantId == tenant.Id
                            && t.Month == prevMonth && t.Year == prevYear
                            && t.StaffId == null
                            && t.Status != DataStatus.Passive);

                    if (prevTarget != null)
                    {
                        target = new Domain.Entities.MonthlyTarget
                        {
                            TenantId = tenant.Id,
                            Month = month,
                            Year = year,
                            StaffId = null,
                            RevenueTarget = prevTarget.RevenueTarget,
                            ProfitTarget = prevTarget.ProfitTarget,
                            DeviceSalesTarget = prevTarget.DeviceSalesTarget,
                            AccessorySalesTarget = prevTarget.AccessorySalesTarget,
                            PrimaryMetric = prevTarget.PrimaryMetric ?? "Gelir",
                            CreatedDate = DateTime.UtcNow,
                            Status = DataStatus.Inserted
                        };
                        _context.MonthlyTargets.Add(target);
                        await _context.SaveChangesAsync();
                    }
                }

                dto.BranchRows.Add(new OwnerBranchTargetRowDto
                {
                    TenantId = tenant.Id,
                    CompanyName = tenant.CompanyName,
                    RevenueTarget = target?.RevenueTarget ?? 0,
                    ProfitTarget = target?.ProfitTarget ?? 0,
                    DeviceSalesTarget = target?.DeviceSalesTarget ?? 0,
                    AccessorySalesTarget = target?.AccessorySalesTarget ?? 0,
                    HasTarget = target != null
                });
            }

            return dto;
        }

        public async Task<bool> SaveBranchTargetAsync(int tenantOwnerId, int userId, OwnerSaveBranchTargetRequest request)
        {
            var owner = await _context.TenantOwners
                .Include(o => o.Tenants)
                .FirstOrDefaultAsync(o => o.Id == tenantOwnerId && o.Status != DataStatus.Passive);

            if (owner == null) return false;

            // Validate that tenant belongs to this owner
            bool isOwnerTenant = owner.Tenants.Any(t => t.Id == request.TenantId && t.Status != DataStatus.Passive);
            if (!isOwnerTenant) return false;

            // Check date window
            int todayDay = TTDateTime.Now.Day;
            bool isCurrentMonth = TTDateTime.Now.Year == request.Year && TTDateTime.Now.Month == request.Month;
            if (isCurrentMonth && (todayDay < 1 || todayDay > 5))
                return false;

            // Upsert store-wide target (StaffId = null)
            var existing = await _context.MonthlyTargets
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.TenantId == request.TenantId
                    && t.Month == request.Month && t.Year == request.Year
                    && t.StaffId == null
                    && t.Status != DataStatus.Passive);

            if (existing != null)
            {
                existing.RevenueTarget = request.RevenueTarget;
                existing.ProfitTarget = request.ProfitTarget;
                existing.DeviceSalesTarget = request.DeviceSalesTarget;
                existing.AccessorySalesTarget = request.AccessorySalesTarget;
                existing.UpdatedDate = DateTime.UtcNow;
                existing.Status = DataStatus.Updated;
            }
            else
            {
                var target = new Domain.Entities.MonthlyTarget
                {
                    TenantId = request.TenantId,
                    Month = request.Month,
                    Year = request.Year,
                    StaffId = null,
                    RevenueTarget = request.RevenueTarget,
                    ProfitTarget = request.ProfitTarget,
                    DeviceSalesTarget = request.DeviceSalesTarget,
                    AccessorySalesTarget = request.AccessorySalesTarget,
                    PrimaryMetric = "Gelir",
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };
                _context.MonthlyTargets.Add(target);
            }

            await _context.SaveChangesAsync();

            // Send notification to the branch
            string tenantName = owner.Tenants.First(t => t.Id == request.TenantId).CompanyName;
            var culture = new System.Globalization.CultureInfo("tr-TR");
            string monthName = culture.DateTimeFormat.GetMonthName(request.Month);
            monthName = char.ToUpper(monthName[0], culture) + monthName.Substring(1);

            var notification = new Domain.Entities.Notification
            {
                Title = "Hedef Belirlendi",
                Message = $"{monthName} {request.Year} d\u00f6nemi i\u00e7in ma\u011faza hedefleri patron taraf\u0131ndan belirlendi. Gelir: \u20ba{request.RevenueTarget:N0}, K\u00e2r: \u20ba{request.ProfitTarget:N0}",
                Type = Domain.Enums.NotificationType.Info,
                TargetType = Domain.Enums.NotificationTargetType.SpecificTenant,
                TargetTenantId = request.TenantId,
                CreatedByUserId = userId,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<OwnerBranchSettingsDto>> GetBranchSettingsAsync(int tenantOwnerId)
        {
            return await _context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.TenantOwnerId == tenantOwnerId && t.Status != DataStatus.Passive)
                .OrderBy(t => t.CompanyName)
                .Select(t => new OwnerBranchSettingsDto
                {
                    TenantId = t.Id,
                    CompanyName = t.CompanyName,
                    ManagerCanViewProfit = t.ManagerCanViewProfit
                })
                .ToListAsync();
        }

        public async Task<bool> ToggleManagerCanViewProfitAsync(int tenantOwnerId, int tenantId, bool canViewProfit)
        {
            var tenant = await _context.Tenants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(t => t.Id == tenantId
                    && t.TenantOwnerId == tenantOwnerId
                    && t.Status != DataStatus.Passive);

            if (tenant == null)
                return false;

            tenant.ManagerCanViewProfit = canViewProfit;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
