using TT.Application.DTOs.Cancellation;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.Supplier;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Services
{
    public class CancellationService : ICancellationService
    {
        private readonly ISaleRepository _saleRepository;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IRepairManager _repairManager;
        private readonly ISupplierManager _supplierManager;

        public CancellationService(
            ISaleRepository saleRepository,
            IPurchaseRepository purchaseRepository,
            IRepairManager repairManager,
            ISupplierManager supplierManager)
        {
            _saleRepository = saleRepository;
            _purchaseRepository = purchaseRepository;
            _repairManager = repairManager;
            _supplierManager = supplierManager;
        }

        public async Task<AllCancellationsViewModel> GetAllCancellationsAsync()
        {
            // 1. Ýptal edilen satýþlar
            IEnumerable<Sale> cancelledSales = await _saleRepository.GetAllAsync(s => s.IsCancelled);
            var salesList = cancelledSales
                .OrderByDescending(s => s.CancelledAt ?? s.CreatedDate)
                .Select(s => new CancelledSaleItemDto
                {
                    SaleId = s.Id,
                    SaleDate = s.CreatedDate,
                    CancelledAt = s.CancelledAt,
                    SaleType = s.SaleType,
                    CustomerName = s.CustomerName,
                    ItemCount = s.ItemCount,
                    TotalQuantity = s.TotalQuantity,
                    GrandTotal = s.GrandTotal,
                    CancellationReason = s.CancellationReason
                })
                .ToList();

            // 2. Ýptal edilen alýmlar
            IEnumerable<Purchase> cancelledPurchases = await _purchaseRepository.GetAllAsync(p => p.IsCancelled);

            IEnumerable<SupplierReadDto> suppliers = await _supplierManager.GetAllAsync();
            Dictionary<int, string> supplierDict = suppliers.ToDictionary(s => s.Id, s => s.CompanyName);

            var purchasesList = cancelledPurchases
                .OrderByDescending(p => p.CancelledAt ?? p.CreatedDate)
                .Select(p => new CancelledPurchaseItemDto
                {
                    PurchaseId = p.Id,
                    PurchaseDate = p.CreatedDate,
                    CancelledAt = p.CancelledAt,
                    PurchaseType = p.PurchaseType,
                    SupplierName = p.SupplierId.HasValue && supplierDict.ContainsKey(p.SupplierId.Value) ? supplierDict[p.SupplierId.Value] : null,
                    ItemCount = p.ItemCount,
                    TotalQuantity = p.TotalQuantity,
                    TotalAmount = p.TotalAmount,
                    Currency = p.Currency,
                    CancellationReason = p.CancellationReason
                })
                .ToList();

            // 3. Ýptal edilen tamirler
            IEnumerable<RepairReadDto> allRepairs = await _repairManager.GetAllAsync();
            var repairsList = allRepairs
                .Where(r => r.RepairStatus == RepairStatus.Cancelled)
                .OrderByDescending(r => r.CreatedDate)
                .Select(r => new CancelledRepairItemDto
                {
                    RepairId = r.Id,
                    TrackingNumber = r.RepairTrackingNumber,
                    RepairDate = r.CreatedDate,
                    CustomerName = r.CustomerName,
                    DeviceInfo = $"{r.DeviceBrandName} {r.DeviceModelName}".Trim(),
                    FaultDescription = r.FaultDescription?.Length > 80 ? r.FaultDescription[..77] + "..." : r.FaultDescription,
                    RepairPrice = r.RepairPrice,
                    CancellationReason = r.CancellationReason
                })
                .ToList();

            return new AllCancellationsViewModel
            {
                CancelledSales = salesList,
                CancelledPurchases = purchasesList,
                CancelledRepairs = repairsList
            };
        }
    }
}
