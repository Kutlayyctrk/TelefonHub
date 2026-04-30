using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.Expense;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairItem;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.Sale;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.UI.Filters;
using TT.UI.Helpers;
using TT.UI.Models;

namespace TT.UI.Controllers
{
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici)]
    [ServiceFilter(typeof(CanViewProfitFilter))]
    public class ReportController : Controller
    {
        private readonly IRepairManager _repairManager;
        private readonly IRepairItemManager _repairItemManager;
        private readonly IPartManager _partManager;
        private readonly IDeviceManager _secondHandDeviceManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IExpenseManager _expenseManager;
        private readonly IFeatureAccessService _featureAccessService;
        private readonly ITenantResolver _tenantResolver;
        private readonly IPurchaseService _purchaseService;
        private readonly ISaleService _saleService;

        public ReportController(
            IRepairManager repairManager,
            IRepairItemManager repairItemManager,
            IPartManager partManager,
            IDeviceManager secondHandDeviceManager,
            IAccessoryManager accessoryManager,
            IExpenseManager expenseManager,
            IFeatureAccessService featureAccessService,
            ITenantResolver tenantResolver,
            IPurchaseService purchaseService,
            ISaleService saleService)
        {
            _repairManager = repairManager;
            _repairItemManager = repairItemManager;
            _partManager = partManager;
            _secondHandDeviceManager = secondHandDeviceManager;
            _accessoryManager = accessoryManager;
            _expenseManager = expenseManager;
            _featureAccessService = featureAccessService;
            _tenantResolver = tenantResolver;
            _purchaseService = purchaseService;
            _saleService = saleService;
        }

        public async Task<IActionResult> Index()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Raporlar";
            ViewData["Breadcrumb"] = "Raporlar";
            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();
            return View();
        }

        #region Genel Gelir Gider Raporu

        [HttpGet]
        public async Task<IActionResult> Sales()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Genel Gelir Gider Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Genel Gelir Gider";
            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            SalesReportViewModel? model = new SalesReportViewModel
            {
                StartDate = TTDateTime.Today.AddMonths(-1),
                EndDate = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sales(SalesReportViewModel model)
        {
            ViewData["Title"] = "Genel Gelir Gider Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Genel Gelir Gider";

            DateTime startDateUtc = model.StartDate.Date;
            DateTime endDateUtc = model.EndDate.Date.AddDays(1);

            // 1. Tamirde kullanılan parçalar (tamamlanan tamirler üzerinden)
            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds) ?? [];

            model.PartUsages = filteredItems.Select(ri => new PartUsageItem
            {
                PartName = ri.PartName,
                RepairId = ri.RepairId,
                QuantityUsed = ri.Quantity,
                UnitPurchasePrice = ri.UnitPurchasePrice
            }).ToList();

            // 2. Cihaz + Aksesuar satışları (Sale tablosundan - doğru tarih bazlı veri)
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(startDateUtc, endDateUtc) ?? [];
            List<DeviceSaleItem> deviceSaleItems = [];
            List<AccessorySaleItem> accessorySaleItems = [];
            decimal accessorySaleVat = 0;
            decimal accessorySaleCommission = 0;
            decimal deviceSaleVat = 0;
            decimal deviceSaleCommission = 0;
            HashSet<int> deviceIdsInSales = [];

            foreach (var historyItem in salesHistory.Where(s => s.SaleId.HasValue))
            {
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(historyItem.SaleId!.Value);
                if (saleDetail == null) continue;

                // Device items from Sale table
                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Device"))
                {
                    decimal itemRatio = saleDetail.SubTotal > 0 ? si.TotalPrice / saleDetail.SubTotal : 0;
                    decimal itemVat = Math.Round(saleDetail.VatAmount * itemRatio, 2);
                    decimal itemComm = Math.Round(saleDetail.CommissionAmount * itemRatio, 2);

                    DeviceReadDto? device = await _secondHandDeviceManager.GetByIdAsync(si.ItemId);
                    deviceIdsInSales.Add(si.ItemId);
                    deviceSaleItems.Add(new DeviceSaleItem
                    {
                        BrandName = device?.BrandName ?? si.ItemName,
                        ModelName = device?.ModelName ?? "",
                        IMEI = device?.IMEI ?? "",
                        Condition = device?.Condition ?? "",
                        PurchasePrice = si.UnitCost,
                        SalePrice = si.UnitPrice,
                        AdditionalCost = device?.AdditionalCost ?? 0,
                        VatAmount = itemVat,
                        CommissionAmount = itemComm,
                        IsSecondHand = si.IsSecondHand ?? device?.IsSecondHand ?? true,
                        SoldDate = saleDetail.SaleDate
                    });
                }

                // Accessory items from Sale table
                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Accessory"))
                {
                    decimal itemRatio = saleDetail.SubTotal > 0 ? si.TotalPrice / saleDetail.SubTotal : 0;
                    decimal itemVat = Math.Round(saleDetail.VatAmount * itemRatio, 2);
                    decimal itemComm = Math.Round(saleDetail.CommissionAmount * itemRatio, 2);

                    accessorySaleItems.Add(new AccessorySaleItem
                    {
                        AccessoryId = si.ItemId,
                        Name = si.ItemName,
                        CategoryName = "",
                        QuantitySold = si.Quantity,
                        UnitPurchasePrice = si.UnitCost,
                        UnitSalePrice = si.UnitPrice,
                        VatAmount = itemVat,
                        CommissionAmount = itemComm
                    });
                }

                // Calculate proportional VAT & Commission
                decimal devSubTotal = saleDetail.Items.Where(i => i.ItemType == "Device").Sum(i => i.UnitPrice * i.Quantity);
                decimal accSubTotal = saleDetail.Items.Where(i => i.ItemType == "Accessory").Sum(i => i.UnitPrice * i.Quantity);
                if (saleDetail.SubTotal > 0)
                {
                    decimal devRatio = devSubTotal / saleDetail.SubTotal;
                    deviceSaleVat += Math.Round(saleDetail.VatAmount * devRatio, 2);
                    deviceSaleCommission += Math.Round(saleDetail.CommissionAmount * devRatio, 2);

                    decimal accRatio = accSubTotal / saleDetail.SubTotal;
                    accessorySaleVat += Math.Round(saleDetail.VatAmount * accRatio, 2);
                    accessorySaleCommission += Math.Round(saleDetail.CommissionAmount * accRatio, 2);
                }
            }

            // Also include legacy device sales (from Device entity, not through Sale table)
            IEnumerable<DeviceReadDto> soldDevices = await _secondHandDeviceManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<DeviceReadDto> soldDevicesList = soldDevices.Where(d => !deviceIdsInSales.Contains(d.Id)).ToList();

            foreach (var d in soldDevicesList)
            {
                deviceSaleItems.Add(new DeviceSaleItem
                {
                    BrandName = d.BrandName ?? "-",
                    ModelName = d.ModelName ?? "",
                    IMEI = d.IMEI,
                    Condition = d.Condition,
                    PurchasePrice = d.PurchasePrice,
                    SalePrice = d.SalePrice,
                    AdditionalCost = d.AdditionalCost,
                    VatAmount = d.VatAmount,
                    CommissionAmount = d.CommissionAmount,
                    IsSecondHand = d.IsSecondHand,
                    SoldDate = d.SoldDate
                });
                deviceSaleVat += d.VatAmount;
                deviceSaleCommission += d.CommissionAmount;
            }

            model.DeviceSales = deviceSaleItems;

            // Also include legacy accessory sales (from Accessory entity, not through Sale table)
            IEnumerable<AccessoryReadDto> soldAccessories = await _accessoryManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            HashSet<int> accIdsInSales = accessorySaleItems
                .Where(a => a.AccessoryId > 0)
                .Select(a => a.AccessoryId)
                .ToHashSet();
            foreach (var a in soldAccessories)
            {
                // Skip if already counted from Sale table (ID-based deduplicate)
                if (accIdsInSales.Contains(a.Id)) continue;
                accessorySaleItems.Add(new AccessorySaleItem
                {
                    AccessoryId = a.Id,
                    Name = a.Name,
                    CategoryName = a.CategoryName,
                    QuantitySold = a.TotalSoldQuantity,
                    UnitPurchasePrice = a.PurchasePrice,
                    UnitSalePrice = a.SalePrice
                });
            }

            model.AccessorySales = accessorySaleItems;

            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            // 4. İşçilik geliri ve tamir sayısı
            model.CompletedRepairCount = completedRepairsList.Count;
            model.RepairTotalRevenue = completedRepairsList.Sum(r => r.RepairPrice);

            model.RepairItems = completedRepairsList.Select(r => new RepairReportItem
            {
                RepairId    = r.Id,
                CustomerName = r.CustomerName,
                DeviceName  = $"{r.DeviceBrandName} {r.DeviceModelName}".Trim(),
                Revenue     = r.RepairPrice,
                PartCost    = r.TotalCost - r.VatAmount - r.CommissionAmount,
                VatAmount   = r.VatAmount,
                CommissionAmount = r.CommissionAmount,
                Profit      = r.TotalProfit
            }).ToList();

            // 5. Giderler
            IEnumerable<ExpenseReadDto> filteredExpenses = await _expenseManager.GetByDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            model.TotalExpenses = filteredExpenses.Sum(e => e.Amount);

            // 6. Stok Alım Gideri
            model.PurchaseTotalAmount = await _purchaseService.GetPaidPurchaseTotalByDateRangeAsync(startDateUtc, endDateUtc);

            // 7. KDV & Komisyon Kesintileri (cihaz satışları + tamamlanan tamirler + aksesuar satışları)
            model.TotalVatAmount = deviceSaleVat
                                 + completedRepairsList.Sum(r => r.VatAmount)
                                 + accessorySaleVat;
            model.TotalCommissionAmount = deviceSaleCommission
                                        + completedRepairsList.Sum(r => r.CommissionAmount)
                                        + accessorySaleCommission;

            return View(model);
        }

        #endregion

        #region Gider Raporu

        [HttpGet]
        public async Task<IActionResult> Expenses()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Gider Raporlar\u0131";
            ViewData["Breadcrumb"] = "Raporlar / Gider Raporlar\u0131";

            ExpenseReportViewModel model = new ExpenseReportViewModel
            {
                StartDate = TTDateTime.Today.AddMonths(-3),
                EndDate = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Expenses(ExpenseReportViewModel model)
        {
            ViewData["Title"] = "Gider Raporları";
            ViewData["Breadcrumb"] = "Raporlar / Gider Raporları";

            DateTime startDateUtc = model.StartDate.Date;
            DateTime endDateUtc = model.EndDate.Date.AddDays(1);

            IEnumerable<ExpenseReadDto> filteredExpenses = await _expenseManager.GetByDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<ExpenseReadDto> filtered = filteredExpenses.ToList();

            model.Expenses = filtered.Select(e => new ExpenseReportItem
            {
                Id = e.Id,
                ExpenseCategory = e.ExpenseCategory,
                CustomCategoryName = e.CustomCategoryName,
                Amount = e.Amount,
                Description = e.Description,
                ExpenseDate = e.ExpenseDate,
                Period = e.Period,
                IsRecurring = e.IsRecurring
            }).ToList();

            return View(model);
        }

        #endregion

        #region Tamir Tamamlanma Raporu

        [HttpGet]
        public async Task<IActionResult> RepairCompletion()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ula\u015ft\u0131n\u0131z. Y\u00fckseltmek i\u00e7in t\u0131klay\u0131n.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Tamir Tamamlanma Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Tamir Tamamlanma";

            RepairCompletionReportViewModel? model = new RepairCompletionReportViewModel
            {
                StartDate = TTDateTime.Today.AddMonths(-1),
                EndDate = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RepairCompletion(RepairCompletionReportViewModel model)
        {
            ViewData["Title"] = "Tamir Tamamlanma Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Tamir Tamamlanma";

            DateTime startDateUtc = model.StartDate.Date;
            DateTime endDateUtc = model.EndDate.Date.AddDays(1);

            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> allRepairItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds) ?? [];

            model.CompletedRepairs = completedRepairsList.Select(r =>
            {
                List<RepairItemReadDto>? items = allRepairItems.Where(ri => ri.RepairId == r.Id).ToList();
                decimal partCost = items.Sum(ri => ri.Quantity * ri.UnitPurchasePrice);

                return new RepairCompletionItem
                {
                    RepairId = r.Id,
                    CustomerName = r.CustomerName,
                    DeviceBrandName = r.DeviceBrandName,
                    DeviceModelName = r.DeviceModelName,
                    FaultDescription = r.FaultDescription,
                    EstimatedPrice = r.EstimatedPrice ?? 0,
                    Revenue = r.RepairPrice,
                    PartCost = partCost,
                    TotalCost = partCost + r.VatAmount + r.CommissionAmount,
                    TotalProfit = r.RepairPrice - partCost - r.VatAmount - r.CommissionAmount,
                    VatAmount = r.VatAmount,
                    CommissionAmount = r.CommissionAmount,
                    RepairStatus = r.RepairStatus,
                    PaymentStatus = r.PaymentStatus,
                    CreatedDate = r.CreatedDate,
                    CompletedDate = r.CompletedDate
                };
            }).ToList();

            return View(model);
        }

        #endregion

        #region Kâr Analizi Raporu

        [HttpGet]
        public async Task<IActionResult> ProfitAnalysis()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ulaştınız. Yükseltmek için tıklayın.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Kâr Analizi Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Kâr Analizi";
            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            ProfitAnalysisReportViewModel model = new ProfitAnalysisReportViewModel
            {
                StartDate = TTDateTime.Today.AddMonths(-1),
                EndDate = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProfitAnalysis(ProfitAnalysisReportViewModel model)
        {
            ViewData["Title"] = "Kâr Analizi Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Kâr Analizi";

            DateTime startDateUtc = model.StartDate.Date;
            DateTime endDateUtc = model.EndDate.Date.AddDays(1);

            List<EfficiencyProductItem> allProducts = await BuildProductListAsync(startDateUtc, endDateUtc);

            model.AllProducts = allProducts;

            model.TopProfitProducts = allProducts
                .OrderByDescending(p => p.Profit)
                .Take(5)
                .ToList();

            // Giderler (Sales raporuyla aynı kaynak)
            IEnumerable<ExpenseReadDto> filteredExpenses = await _expenseManager.GetByDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            model.TotalExpenses = filteredExpenses.Sum(e => e.Amount);

            // KDV & Komisyon (Sales raporuyla aynı mantık)
            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            decimal deviceSaleVat = 0, deviceSaleCommission = 0;
            decimal accessorySaleVat = 0, accessorySaleCommission = 0;
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(startDateUtc, endDateUtc) ?? [];
            HashSet<int> deviceIdsInSales = [];

            foreach (var historyItem in salesHistory.Where(s => s.SaleId.HasValue))
            {
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(historyItem.SaleId!.Value);
                if (saleDetail == null) continue;

                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Device"))
                    deviceIdsInSales.Add(si.ItemId);

                decimal devSubTotal = saleDetail.Items.Where(i => i.ItemType == "Device").Sum(i => i.UnitPrice * i.Quantity);
                decimal accSubTotal = saleDetail.Items.Where(i => i.ItemType == "Accessory").Sum(i => i.UnitPrice * i.Quantity);
                if (saleDetail.SubTotal > 0)
                {
                    decimal devRatio = devSubTotal / saleDetail.SubTotal;
                    deviceSaleVat += Math.Round(saleDetail.VatAmount * devRatio, 2);
                    deviceSaleCommission += Math.Round(saleDetail.CommissionAmount * devRatio, 2);

                    decimal accRatio = accSubTotal / saleDetail.SubTotal;
                    accessorySaleVat += Math.Round(saleDetail.VatAmount * accRatio, 2);
                    accessorySaleCommission += Math.Round(saleDetail.CommissionAmount * accRatio, 2);
                }
            }

            IEnumerable<DeviceReadDto> soldDevices = await _secondHandDeviceManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            foreach (var d in soldDevices.Where(d => !deviceIdsInSales.Contains(d.Id)))
            {
                deviceSaleVat += d.VatAmount;
                deviceSaleCommission += d.CommissionAmount;
            }

            model.TotalVatAmount = deviceSaleVat
                                 + completedRepairsList.Sum(r => r.VatAmount)
                                 + accessorySaleVat;
            model.TotalCommissionAmount = deviceSaleCommission
                                        + completedRepairsList.Sum(r => r.CommissionAmount)
                                        + accessorySaleCommission;

            // Kategori Bazlı Kâr
            string[] categories = ["2.El Cihaz", "Sıfır Cihaz", "Aksesuar", "Tamir"];
            model.CategoryBreakdown = categories.Select(cat => new CategoryProfitItem
            {
                Category = cat,
                Revenue = allProducts.Where(p => p.Category == cat).Sum(p => p.Revenue),
                Cost = allProducts.Where(p => p.Category == cat).Sum(p => p.Cost)
            }).ToList();

            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            return View(model);
        }

        #endregion

        #region Dönem Karşılaştırma Raporu

        [HttpGet]
        public async Task<IActionResult> PeriodComparison()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ulaştınız. Yükseltmek için tıklayın.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Dönem Karşılaştırma Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Dönem Karşılaştırma";
            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            PeriodComparisonReportViewModel model = new PeriodComparisonReportViewModel
            {
                Period1Start = TTDateTime.Today.AddMonths(-2),
                Period1End = TTDateTime.Today.AddMonths(-1),
                Period2Start = TTDateTime.Today.AddMonths(-1),
                Period2End = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PeriodComparison(PeriodComparisonReportViewModel model)
        {
            ViewData["Title"] = "Dönem Karşılaştırma Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Dönem Karşılaştırma";

            model.Period1 = await BuildPeriodMetricsAsync(model.Period1Start.Date, model.Period1End.Date.AddDays(1));
            model.Period2 = await BuildPeriodMetricsAsync(model.Period2Start.Date, model.Period2End.Date.AddDays(1));
            model.HasData = true;

            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            return View(model);
        }

        #endregion

        #region Stok Hızı Analizi Raporu

        [HttpGet]
        public async Task<IActionResult> StockTurnover()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ulaştınız. Yükseltmek için tıklayın.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Stok Hızı Analizi Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Stok Hızı Analizi";

            StockTurnoverReportViewModel model = new StockTurnoverReportViewModel
            {
                StartDate = TTDateTime.Today.AddMonths(-1),
                EndDate = TTDateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StockTurnover(StockTurnoverReportViewModel model)
        {
            ViewData["Title"] = "Stok Hızı Analizi Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Stok Hızı Analizi";

            DateTime startDateUtc = model.StartDate.Date;
            DateTime endDateUtc = model.EndDate.Date.AddDays(1);

            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds) ?? [];

            // Fetch only accessories sold in date range (SQL-level filtering)
            IEnumerable<AccessoryReadDto> soldAccessories = (await _accessoryManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? []).ToList();

            // Fetch only parts referenced in repair items (SQL-level filtering by IDs)
            List<int> usedPartIds = filteredItems.Select(ri => ri.PartId).Distinct().ToList();
            IEnumerable<PartReadDto> usedParts = usedPartIds.Count > 0
                ? await _partManager.GetByIdsAsync(usedPartIds)
                : [];

            List<StockTurnoverItem> turnoverItems = [];

            foreach (PartReadDto p in usedParts)
            {
                int sold = filteredItems.Where(ri => ri.PartName == p.Name).Sum(ri => ri.Quantity);
                if (sold > 0)
                {
                    int avgStock = Math.Max(1, p.StockQuantity + sold / 2);
                    turnoverItems.Add(new StockTurnoverItem
                    {
                        Name = p.Name,
                        Category = "Tamir",
                        QuantitySold = sold,
                        AverageStock = avgStock
                    });
                }
            }

            foreach (AccessoryReadDto a in soldAccessories)
            {
                int sold = a.TotalSoldQuantity;
                if (sold > 0)
                {
                    int avgStock = Math.Max(1, a.StockQuantity + sold / 2);
                    turnoverItems.Add(new StockTurnoverItem
                    {
                        Name = a.Name,
                        Category = "Aksesuar",
                        QuantitySold = sold,
                        AverageStock = avgStock
                    });
                }
            }

            model.AllTurnoverProducts = turnoverItems;

            model.StockTurnoverProducts = turnoverItems
                .OrderByDescending(t => t.TurnoverRate)
                .Take(5)
                .ToList();

            return View(model);
        }

        #endregion

        #region Private Helpers

        private async Task<List<EfficiencyProductItem>> BuildProductListAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds) ?? [];

            IEnumerable<DeviceReadDto> soldDevices = await _secondHandDeviceManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<DeviceReadDto> soldDevicesList = soldDevices.ToList();

            List<EfficiencyProductItem> allProducts = [];

            // Tamir: her tamire ait parça maliyetini ve tamir gelirini eşleştir
            foreach (RepairReadDto r in completedRepairsList)
            {
                List<RepairItemReadDto> repairParts = filteredItems.Where(ri => ri.RepairId == r.Id).ToList();
                decimal partCost = repairParts.Sum(ri => ri.Quantity * ri.UnitPurchasePrice);
                string deviceName = $"{r.DeviceBrandName} {r.DeviceModelName}".Trim();
                if (string.IsNullOrEmpty(deviceName)) deviceName = "Tamir";
                allProducts.Add(new EfficiencyProductItem
                {
                    Name = deviceName,
                    Category = "Tamir",
                    QuantitySold = 1,
                    Revenue = r.RepairPrice,
                    Cost = partCost
                });
            }

            // Sale table data (accurate per-transaction for both accessories and devices)
            HashSet<int> deviceIdsInSales = new HashSet<int>();
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(startDateUtc, endDateUtc) ?? [];
            foreach (var historyItem in salesHistory.Where(s => s.SaleId.HasValue))
            {
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(historyItem.SaleId!.Value);
                if (saleDetail == null) continue;

                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Accessory"))
                {
                    allProducts.Add(new EfficiencyProductItem
                    {
                        Name = si.ItemName,
                        Category = "Aksesuar",
                        QuantitySold = si.Quantity,
                        Revenue = si.UnitPrice * si.Quantity,
                        Cost = si.UnitCost * si.Quantity
                    });
                }

                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Device"))
                {
                    deviceIdsInSales.Add(si.ItemId);
                    DeviceReadDto? device = await _secondHandDeviceManager.GetByIdAsync(si.ItemId);
                    allProducts.Add(new EfficiencyProductItem
                    {
                        Name = si.ItemName,
                        Category = device?.IsSecondHand == true ? "2.El Cihaz" : "Sıfır Cihaz",
                        QuantitySold = si.Quantity,
                        Revenue = si.UnitPrice * si.Quantity,
                        Cost = si.UnitCost * si.Quantity
                    });
                }
            }

            // Legacy device sales (not in Sale table)
            foreach (DeviceReadDto d in soldDevicesList.Where(d => !deviceIdsInSales.Contains(d.Id)))
            {
                string deviceName = $"{d.BrandName ?? ""} {d.ModelName ?? d.CustomModelName ?? ""}".Trim();
                if (string.IsNullOrEmpty(deviceName)) deviceName = "Cihaz";
                allProducts.Add(new EfficiencyProductItem
                {
                    Name = deviceName,
                    Category = d.IsSecondHand ? "2.El Cihaz" : "Sıfır Cihaz",
                    QuantitySold = 1,
                    Revenue = d.SalePrice,
                    Cost = d.TotalCost
                });
            }

            return allProducts;
        }

        private async Task<PeriodMetrics> BuildPeriodMetricsAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            PeriodMetrics metrics = new();

            // Tamirler
            IEnumerable<RepairReadDto> completedRepairs = await _repairManager.GetCompletedInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            List<RepairReadDto> completedRepairsList = completedRepairs.ToList();

            List<int> completedRepairIds = completedRepairsList.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(completedRepairIds) ?? [];

            metrics.RepairCount = completedRepairsList.Count;
            metrics.RepairRevenue = completedRepairsList.Sum(r => r.RepairPrice);
            decimal repairPartCost = 0;
            foreach (RepairReadDto r in completedRepairsList)
            {
                decimal partCost = filteredItems.Where(ri => ri.RepairId == r.Id).Sum(ri => ri.Quantity * ri.UnitPurchasePrice);
                repairPartCost += partCost;
            }
            metrics.RepairProfit = metrics.RepairRevenue - repairPartCost;

            // Sale table data
            HashSet<int> deviceIdsInSales = [];
            List<SalesHistoryItemDto> salesHistory = await _saleService.GetSalesHistoryAsync(startDateUtc, endDateUtc) ?? [];
            foreach (var historyItem in salesHistory.Where(s => s.SaleId.HasValue))
            {
                SaleDetailViewModel? saleDetail = await _saleService.GetSaleDetailAsync(historyItem.SaleId!.Value);
                if (saleDetail == null) continue;

                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Accessory"))
                {
                    decimal revenue = si.UnitPrice * si.Quantity;
                    decimal cost = si.UnitCost * si.Quantity;
                    metrics.AccessorySalesCount += si.Quantity;
                    metrics.AccessoryRevenue += revenue;
                    metrics.AccessoryProfit += revenue - cost;
                }

                foreach (var si in saleDetail.Items.Where(i => i.ItemType == "Device"))
                {
                    deviceIdsInSales.Add(si.ItemId);
                    DeviceReadDto? device = await _secondHandDeviceManager.GetByIdAsync(si.ItemId);
                    decimal revenue = si.UnitPrice * si.Quantity;
                    decimal cost = si.UnitCost * si.Quantity;
                    bool isSecondHand = si.IsSecondHand ?? device?.IsSecondHand ?? true;

                    if (isSecondHand)
                    {
                        metrics.SecondHandDeviceSalesCount += si.Quantity;
                        metrics.SecondHandDeviceRevenue += revenue;
                        metrics.SecondHandDeviceProfit += revenue - cost;
                    }
                    else
                    {
                        metrics.NewDeviceSalesCount += si.Quantity;
                        metrics.NewDeviceRevenue += revenue;
                        metrics.NewDeviceProfit += revenue - cost;
                    }
                }
            }

            // Legacy device sales (not in Sale table)
            IEnumerable<DeviceReadDto> soldDevices = await _secondHandDeviceManager.GetSoldInDateRangeAsync(startDateUtc, endDateUtc) ?? [];
            foreach (DeviceReadDto d in soldDevices.Where(d => !deviceIdsInSales.Contains(d.Id)))
            {
                if (d.IsSecondHand)
                {
                    metrics.SecondHandDeviceSalesCount++;
                    metrics.SecondHandDeviceRevenue += d.SalePrice;
                    metrics.SecondHandDeviceProfit += d.SalePrice - d.TotalCost;
                }
                else
                {
                    metrics.NewDeviceSalesCount++;
                    metrics.NewDeviceRevenue += d.SalePrice;
                    metrics.NewDeviceProfit += d.SalePrice - d.TotalCost;
                }
            }

            // Genel toplamlar
            metrics.TotalRevenue = metrics.RepairRevenue + metrics.SecondHandDeviceRevenue + metrics.NewDeviceRevenue + metrics.AccessoryRevenue;
            metrics.TotalProfit = metrics.RepairProfit + metrics.SecondHandDeviceProfit + metrics.NewDeviceProfit + metrics.AccessoryProfit;

            return metrics;
        }

        #endregion

        #region Envanter Sayım Raporu

        [HttpGet]
        public async Task<IActionResult> InventoryCount()
        {
            ViewData["Title"] = "Envanter Sayım Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Envanter Sayım";

            IEnumerable<PartReadDto> parts = await _partManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync() ?? [];
            IEnumerable<DeviceReadDto> unsoldDevices = await _secondHandDeviceManager.GetUnsoldAsync() ?? [];

            InventoryCountReportViewModel? model = new InventoryCountReportViewModel
            {
                IsSubmitted = false,
                Parts = parts.Select(p => new InventoryCountPartItem
                {
                    PartId = p.Id,
                    Name = p.Name,
                    CategoryName = p.CategoryName,
                    BarcodeNumber = p.BarcodeNumber,
                    SystemQuantity = p.StockQuantity,
                    CountedQuantity = p.StockQuantity,
                    PurchasePrice = p.PurchasePrice,
                    SalePrice = p.SalePrice
                }).ToList(),
                Accessories = accessories.Select(a => new InventoryCountAccessoryItem
                {
                    AccessoryId = a.Id,
                    Name = a.Name,
                    CategoryName = a.CategoryName,
                    BarcodeNumber = a.BarcodeNumber,
                    SystemQuantity = a.StockQuantity,
                    CountedQuantity = a.StockQuantity,
                    PurchasePrice = a.PurchasePrice,
                    SalePrice = a.SalePrice
                }).ToList(),
                SecondHandDevices = unsoldDevices.Where(d => d.IsSecondHand).Select(d => new InventoryCountDeviceItem
                {
                    DeviceId = d.Id,
                    Name = $"{d.BrandName} {d.ModelName}".Trim(),
                    IMEI = d.IMEI,
                    SystemQuantity = 1,
                    CountedQuantity = 1,
                    PurchasePrice = d.PurchasePrice,
                    SalePrice = d.SalePrice
                }).ToList(),
                NewDevices = unsoldDevices.Where(d => !d.IsSecondHand).Select(d => new InventoryCountDeviceItem
                {
                    DeviceId = d.Id,
                    Name = $"{d.BrandName} {d.ModelName}".Trim(),
                    IMEI = d.IMEI,
                    SystemQuantity = 1,
                    CountedQuantity = 1,
                    PurchasePrice = d.PurchasePrice,
                    SalePrice = d.SalePrice
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InventoryCount(InventoryCountReportViewModel model)
        {
            ViewData["Title"] = "Envanter Sayım Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Envanter Sayım";

            model.IsSubmitted = true;

            IEnumerable<PartReadDto> parts = await _partManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync() ?? [];
            IEnumerable<DeviceReadDto> unsoldDevices = await _secondHandDeviceManager.GetUnsoldAsync() ?? [];

            // Sistem stoklarını güncelle (kullanıcının girdiği sayım değerlerini koru)
            foreach (InventoryCountPartItem partItem in model.Parts)
            {
                PartReadDto? systemPart = parts.FirstOrDefault(p => p.Id == partItem.PartId);
                if (systemPart != null)
                {
                    partItem.Name = systemPart.Name;
                    partItem.CategoryName = systemPart.CategoryName;
                    partItem.BarcodeNumber = systemPart.BarcodeNumber;
                    partItem.SystemQuantity = systemPart.StockQuantity;
                    partItem.PurchasePrice = systemPart.PurchasePrice;
                    partItem.SalePrice = systemPart.SalePrice;
                }
            }

            foreach (InventoryCountAccessoryItem accItem in model.Accessories)
            {
                AccessoryReadDto? systemAcc = accessories.FirstOrDefault(a => a.Id == accItem.AccessoryId);
                if (systemAcc != null)
                {
                    accItem.Name = systemAcc.Name;
                    accItem.CategoryName = systemAcc.CategoryName;
                    accItem.BarcodeNumber = systemAcc.BarcodeNumber;
                    accItem.SystemQuantity = systemAcc.StockQuantity;
                    accItem.PurchasePrice = systemAcc.PurchasePrice;
                    accItem.SalePrice = systemAcc.SalePrice;
                }
            }

            foreach (InventoryCountDeviceItem deviceItem in model.SecondHandDevices)
            {
                DeviceReadDto? systemDevice = unsoldDevices.FirstOrDefault(d => d.Id == deviceItem.DeviceId && d.IsSecondHand);
                if (systemDevice != null)
                {
                    deviceItem.Name = $"{systemDevice.BrandName} {systemDevice.ModelName}".Trim();
                    deviceItem.IMEI = systemDevice.IMEI;
                    deviceItem.SystemQuantity = 1;
                    deviceItem.PurchasePrice = systemDevice.PurchasePrice;
                    deviceItem.SalePrice = systemDevice.SalePrice;
                }
            }

            foreach (InventoryCountDeviceItem deviceItem in model.NewDevices)
            {
                DeviceReadDto? systemDevice = unsoldDevices.FirstOrDefault(d => d.Id == deviceItem.DeviceId && !d.IsSecondHand);
                if (systemDevice != null)
                {
                    deviceItem.Name = $"{systemDevice.BrandName} {systemDevice.ModelName}".Trim();
                    deviceItem.IMEI = systemDevice.IMEI;
                    deviceItem.SystemQuantity = 1;
                    deviceItem.PurchasePrice = systemDevice.PurchasePrice;
                    deviceItem.SalePrice = systemDevice.SalePrice;
                }
            }

            return View(model);
        }

        #endregion
        
        #region Tüm Envanter Değer Raporu

        [HttpGet]
        public async Task<IActionResult> TotalInventoryValue()
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            if (!await _featureAccessService.HasReportsAccessAsync(tenantId))
            {
                TempData["Error"] = "Plan limitinize ulaştınız. Yükseltmek için tıklayın.";
                return RedirectToAction("Renew", "Subscription");
            }

            ViewData["Title"] = "Tüm Envanter Değer Raporu";
            ViewData["Breadcrumb"] = "Raporlar / Tüm Envanter Değer";
            ViewBag.HasUnpaidDeferredPurchases = await _purchaseService.HasUnpaidDeferredPurchasesAsync();

            var accessoryStats = await _accessoryManager.GetInventoryValueStatsAsync();
            var partStats = await _partManager.GetInventoryValueStatsAsync();
            var newDeviceStats = await _secondHandDeviceManager.GetInventoryValueStatsAsync(isSecondHand: false);
            var secondHandDeviceStats = await _secondHandDeviceManager.GetInventoryValueStatsAsync(isSecondHand: true);

            InventoryValueReportViewModel model = new InventoryValueReportViewModel
            {
                Categories = new List<InventoryValueCategoryItem>
                {
                    new InventoryValueCategoryItem
                    {
                        CategoryName = "Aksesuar",
                        ItemCount = accessoryStats.TotalCount,
                        TotalCost = accessoryStats.TotalCost,
                        TotalSaleValue = accessoryStats.TotalSaleValue
                    },
                    new InventoryValueCategoryItem
                    {
                        CategoryName = "Yedek Parça",
                        ItemCount = partStats.TotalCount,
                        TotalCost = partStats.TotalCost,
                        TotalSaleValue = 0   // Yedek parçalarda satış fiyatı kullanılmıyor
                    },
                    new InventoryValueCategoryItem
                    {
                        CategoryName = "Sıfır Cihaz",
                        ItemCount = newDeviceStats.TotalCount,
                        TotalCost = newDeviceStats.TotalCost,
                        TotalSaleValue = newDeviceStats.TotalSaleValue
                    },
                    new InventoryValueCategoryItem
                    {
                        CategoryName = "2. El Cihaz",
                        ItemCount = secondHandDeviceStats.TotalCount,
                        TotalCost = secondHandDeviceStats.TotalCost,
                        TotalSaleValue = secondHandDeviceStats.TotalSaleValue
                    }
                }
            };

            model.TotalItems = model.Categories.Sum(c => c.ItemCount);
            model.TotalCost = model.Categories.Sum(c => c.TotalCost);
            model.TotalSaleValue = model.Categories.Sum(c => c.TotalSaleValue);

            return View(model);
        }

        #endregion
    }
}
