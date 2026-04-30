using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.DailyClose;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.Expense;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairItem;
using TT.Application.DTOs.Sale;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Services
{
    public class DailyCloseReportService : IDailyCloseReportService
    {
        private readonly IRepairManager _repairManager;
        private readonly IRepairItemManager _repairItemManager;
        private readonly IDeviceManager _deviceManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IExpenseManager _expenseManager;
        private readonly IPurchaseService _purchaseService;
        private readonly ISaleService _saleService;

        public DailyCloseReportService(
            IRepairManager repairManager,
            IRepairItemManager repairItemManager,
            IDeviceManager deviceManager,
            IAccessoryManager accessoryManager,
            IExpenseManager expenseManager,
            IPurchaseService purchaseService,
            ISaleService saleService)
        {
            _repairManager = repairManager;
            _repairItemManager = repairItemManager;
            _deviceManager = deviceManager;
            _accessoryManager = accessoryManager;
            _expenseManager = expenseManager;
            _purchaseService = purchaseService;
            _saleService = saleService;
        }

        public async Task<DailyCloseReportResult> GetDailyCloseSummariesAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<RepairReadDto> paidRepairs = await _repairManager.GetPaidInDateRangeAsync(startDateUtc, endDateUtc);
            List<RepairReadDto> completedRepairsList = paidRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds);

            IEnumerable<DeviceReadDto> soldDevices = await _deviceManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc);
            List<DeviceReadDto> soldDevicesList = soldDevices.ToList();

            IEnumerable<ExpenseReadDto> filteredExpenses = await _expenseManager.GetByDateRangeAsync(startDateUtc, endDateUtc);
            List<ExpenseReadDto> filteredExpensesList = filteredExpenses.ToList();

            // Get sales history from Sale table for accurate per-day accessory data
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(startDateUtc, endDateUtc);

            // Pre-fetch all sale details in one pass to avoid N+1 queries
            HashSet<int> uniqueSaleIds = salesHistory
                .Where(s => s.SaleId.HasValue)
                .Select(s => s.SaleId!.Value)
                .ToHashSet();
            Dictionary<int, SaleDetailViewModel> saleDetailsCache = new();
            foreach (int saleId in uniqueSaleIds)
            {
                SaleDetailViewModel? detail = await _saleService.GetSaleDetailAsync(saleId);
                if (detail != null)
                    saleDetailsCache[saleId] = detail;
            }

            // Build per-day accessory revenue and cost from Sale table
            Dictionary<DateTime, decimal> dailyAccRevenue = new();
            Dictionary<DateTime, decimal> dailyAccCost = new();
            foreach (var (saleId, saleDetail) in saleDetailsCache)
            {
                DateTime saleDate = saleDetail.SaleDate.Date;
                var accItems = saleDetail.Items.Where(i => i.ItemType == "Accessory").ToList();
                if (accItems.Count == 0) continue;

                decimal accRevenue = accItems.Sum(i => i.UnitPrice * i.Quantity);
                decimal accCost = accItems.Sum(i => i.UnitCost * i.Quantity);

                dailyAccRevenue[saleDate] = dailyAccRevenue.GetValueOrDefault(saleDate) + accRevenue;
                dailyAccCost[saleDate] = dailyAccCost.GetValueOrDefault(saleDate) + accCost;
            }

            // Group by date
            DateTime current = startDateUtc.Date;
            List<DailyCloseSummaryDto> records = [];

            while (current < endDateUtc)
            {
                DateTime dayStart = current;

                List<RepairReadDto> dayRepairs = completedRepairsList
                    .Where(r => GetEffectiveDate(r).Date == current)
                    .ToList();

                HashSet<int> dayRepairIds = dayRepairs.Select(r => r.Id).ToHashSet();
                List<RepairItemReadDto> dayRepairItems = filteredItems.Where(ri => dayRepairIds.Contains(ri.RepairId)).ToList();

                decimal repairLaborRevenue = dayRepairs.Sum(r => r.RepairPrice);

                decimal deviceRevenue = soldDevicesList
                    .Where(d => GetDeviceEffectiveDate(d).Date == current)
                    .Sum(d => d.SalePrice);

                decimal accessoryRevenue = dailyAccRevenue.GetValueOrDefault(current);

                decimal totalRevenue = repairLaborRevenue + deviceRevenue + accessoryRevenue;

                decimal totalExpense = filteredExpensesList
                    .Where(e => e.ExpenseDate.Date == current)
                    .Sum(e => e.Amount);

                // Include cost in expense for net profit calculation
                decimal repairPartCost = dayRepairItems.Sum(ri => ri.Quantity * ri.UnitPurchasePrice);
                decimal deviceCost = soldDevicesList
                    .Where(d => GetDeviceEffectiveDate(d).Date == current)
                    .Sum(d => d.TotalCost);
                decimal accessoryCost = dailyAccCost.GetValueOrDefault(current);

                decimal totalCostAndExpense = totalExpense + repairPartCost + deviceCost + accessoryCost;

                decimal purchaseExpense = await _purchaseService.GetPaidPurchaseTotalByDateAsync(current);

                if (totalRevenue > 0 || totalExpense > 0 || dayRepairs.Count > 0 || purchaseExpense > 0)
                {
                    records.Add(new DailyCloseSummaryDto
                    {
                        Date = current,
                        TotalRevenue = totalRevenue,
                        TotalExpense = totalCostAndExpense,
                        PurchaseExpense = purchaseExpense,
                        CompletedRepairsCount = dayRepairs.Count
                    });
                }

                current = current.AddDays(1);
            }

            return new DailyCloseReportResult { DailyRecords = records };
        }

        public async Task<DailyCloseDetailResult> GetDailyCloseDetailAsync(DateTime dateUtc)
        {
            DateTime dayStart = dateUtc.Date;
            DateTime dayEnd = dayStart.AddDays(1);

            IEnumerable<RepairReadDto> paidRepairs = await _repairManager.GetPaidInDateRangeAsync(dayStart, dayEnd);
            List<RepairReadDto> dayRepairs = paidRepairs.ToList();

            List<int> dayRepairIds = dayRepairs.Select(r => r.Id).ToList();
            List<RepairItemReadDto> dayRepairItems = await _repairItemManager.GetByRepairIdsAsync(dayRepairIds);

            IEnumerable<DeviceReadDto> soldDevices = await _deviceManager.GetSoldInDateRangeAsync(dayStart, dayEnd);
            List<DeviceReadDto> daySoldDevices = soldDevices.ToList();

            IEnumerable<ExpenseReadDto> expenses = await _expenseManager.GetByDateRangeAsync(dayStart, dayEnd);
            List<ExpenseReadDto> dayExpenses = expenses.ToList();

            decimal purchaseExpense = await _purchaseService.GetPaidPurchaseTotalByDateAsync(dayStart);

            // Get accessory data from Sale table for accurate per-day data
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(dayStart, dayEnd);
            decimal accRevenue = 0;
            decimal accCost = 0;

            // Pre-fetch all sale details to avoid N+1
            HashSet<int> uniqueSaleIds = salesHistory
                .Where(s => s.SaleId.HasValue)
                .Select(s => s.SaleId!.Value)
                .ToHashSet();

            foreach (int saleId in uniqueSaleIds)
            {
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(saleId);
                if (saleDetail == null) continue;

                var accItems = saleDetail.Items.Where(i => i.ItemType == "Accessory").ToList();
                if (accItems.Count == 0) continue;

                decimal lineRevenue = accItems.Sum(i => i.UnitPrice * i.Quantity);
                accCost += accItems.Sum(i => i.UnitCost * i.Quantity);

                accRevenue += lineRevenue;
            }

            DailyCloseDetailResult result = new DailyCloseDetailResult
            {
                Date = dayStart,
                PurchaseExpense = purchaseExpense,
                RepairRevenue = dayRepairs.Sum(r => r.RepairPrice),
                RepairPartCost = dayRepairItems.Sum(ri => ri.Quantity * ri.UnitPurchasePrice),
                AccessoryRevenue = accRevenue,
                AccessoryCost = accCost,
                DeviceRevenue = daySoldDevices.Sum(d => d.SalePrice),
                DeviceCost = daySoldDevices.Sum(d => d.TotalCost),
                TotalExpenses = dayExpenses.Sum(e => e.Amount),
                Expenses = dayExpenses.Select(e => new DailyCloseExpenseDto
                {
                    CategoryName = e.ExpenseCategory.ToString(),
                    Amount = e.Amount,
                    Description = e.Description
                }).ToList(),
                CompletedRepairs = dayRepairs.Select(r =>
                {
                    List<RepairItemReadDto> items = dayRepairItems.Where(ri => ri.RepairId == r.Id).ToList();
                    return new DailyCloseRepairDto
                    {
                        RepairId = r.Id,
                        CustomerName = r.CustomerName,
                        DeviceBrandName = r.DeviceBrandName,
                        DeviceModelName = r.DeviceModelName,
                        FaultDescription = r.FaultDescription,
                        RepairPrice = r.RepairPrice,
                        PartCost = items.Sum(ri => ri.Quantity * ri.UnitPurchasePrice),
                        RepairStatus = (int)r.RepairStatus,
                        PaymentStatus = (int)r.PaymentStatus
                    };
                }).ToList()
            };

            return result;
        }

        private static DateTime GetEffectiveDate(RepairReadDto r) =>
            r.PaymentDate ?? r.CompletedDate ?? r.CreatedDate;

        private static DateTime GetDeviceEffectiveDate(DeviceReadDto d) =>
            d.SoldDate ?? d.CreatedDate;
    }
}
