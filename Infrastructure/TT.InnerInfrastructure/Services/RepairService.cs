using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Customer;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.RepairItem;
using TT.Application.DTOs.RepairModels;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Services
{
    public class RepairService : IRepairService
    {
        private readonly IRepairManager _repairManager;
        private readonly IRepairItemManager _repairItemManager;
        private readonly ICustomerManager _customerManager;
        private readonly IDeviceBrandManager _deviceBrandManager;
        private readonly IDeviceModelManager _deviceModelManager;
        private readonly IPartCategoryManager _partCategoryManager;
        private readonly IPartManager _partManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<RepairService> _logger;
        private readonly IPurchaseService _purchaseService;
        private readonly ISupplierManager _supplierManager;

        public RepairService(
            IRepairManager repairManager,
            IRepairItemManager repairItemManager,
            ICustomerManager customerManager,
            IDeviceBrandManager deviceBrandManager,
            IDeviceModelManager deviceModelManager,
            IPartCategoryManager partCategoryManager,
            IPartManager partManager,
            IUnitOfWork unitOfWork,
            ILogger<RepairService> logger,
            IPurchaseService purchaseService,
            ISupplierManager supplierManager)
        {
            _repairManager = repairManager;
            _repairItemManager = repairItemManager;
            _customerManager = customerManager;
            _deviceBrandManager = deviceBrandManager;
            _deviceModelManager = deviceModelManager;
            _partCategoryManager = partCategoryManager;
            _partManager = partManager;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _purchaseService = purchaseService;
            _supplierManager = supplierManager;
        }

        public async Task<RepairIndexModel> GetIndexModelAsync(int page, int pageSize, string? filter = null, string? status = null, string? searchQuery = null)
        {
            if (page < 1) page = 1;

            var pagedResult = await _repairManager.GetSearchPagedAsync(page, pageSize, filter, status, searchQuery);
            List<RepairReadDto> pagedRepairs = pagedResult.Items.ToList();
            int totalCount = pagedResult.TotalCount;
            int totalPages = pagedResult.TotalPages;

            List<int> repairIds = pagedRepairs.Select(r => r.Id).ToList();
            List<RepairItemReadDto> filteredItems = await _repairItemManager.GetByRepairIdsAsync(repairIds);

            int pendingCount = await _repairManager.CountByStatusAsync(RepairStatus.Pending);
            int beingRepairedCount = await _repairManager.CountByStatusAsync(RepairStatus.BeingRepaired);
            int repairedCount = await _repairManager.CountByStatusAsync(RepairStatus.Repaired);
            int deliveredCount = await _repairManager.CountByStatusAsync(RepairStatus.Delivered);
            int cancelledCount = await _repairManager.CountByStatusAsync(RepairStatus.Cancelled);

            return new RepairIndexModel
            {
                PendingCount = pendingCount,
                BeingRepairedCount = beingRepairedCount,
                RepairedCount = repairedCount,
                DeliveredCount = deliveredCount,
                CancelledCount = cancelledCount,
                Repairs = pagedRepairs,
                RepairItemsMap = filteredItems.GroupBy(i => i.RepairId)
                                         .ToDictionary(g => g.Key, g => g.ToList()),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,
                HasPreviousPage = page > 1,
                HasNextPage = page < totalPages
            };
        }

        public async Task<RepairReadDto?> GetByIdAsync(int id)
        {
            return await _repairManager.GetByIdAsync(id);
        }

        public async Task<RepairReadDto> CreateAsync(RepairCreateDto dto)
        {
            return await _repairManager.CreateAsync(dto);
        }

        public async Task<RepairReadDto> UpdateAsync(RepairUpdateDto dto)
        {
            RepairReadDto result = await _repairManager.UpdateAsync(dto);
            return result;
        }

        public async Task DeleteAsync(int id)
        {
            await _repairManager.DeleteAsync(new Application.DTOs.Repair.RepairDeleteDto { Id = id });
        }

        public async Task<IEnumerable<RepairDeadlineDto>> GetActiveDeadlinesAsync()
        {
            List<RepairDeadlineProjection> projections = await _repairManager.GetActiveDeadlineProjectionsAsync();
            return projections
                .Select(r => new RepairDeadlineDto
                {
                    Id = r.Id,
                    CustomerName = r.CustomerName,
                    DeliveryDeadline = r.DeliveryDeadline.ToString("o"),
                    RepairStatus = r.RepairStatus.ToString()
                })
                .ToList();
        }

        public async Task<RepairDropdownModel> GetDropdownsAsync()
        {
            IEnumerable<CustomerReadDto> customers = await _customerManager.GetAllAsync();
            IEnumerable<DeviceBrandReadDto> brands = await _deviceBrandManager.GetAllAsync();
            IEnumerable<DeviceModelReadDto> models = await _deviceModelManager.GetAllAsync();

            return new RepairDropdownModel
            {
                Customers = customers,
                Brands = brands,
                Models = models
            };
        }

        public async Task<RepairPartDropdownModel> GetPartDropdownsAsync(int repairId)
        {
            IEnumerable<PartCategoryReadDto> categories = await _partCategoryManager.GetAllAsync();
            List<RepairItemReadDto> repairItems = await _repairItemManager.GetByRepairIdsAsync([repairId]);
            IEnumerable<Application.DTOs.Supplier.SupplierReadDto> suppliers = await _supplierManager.GetAllAsync();

            return new RepairPartDropdownModel
            {
                PartCategories = categories,
                RepairItems = repairItems,
                Suppliers = suppliers
            };
        }

        public async Task AddRepairItemAsync(int repairId, int partId, int quantity, RepairUpdateDto repairDto)
        {
            repairDto.Id = repairId;
            await SaveRepairFormAsync(repairDto);

            if (partId <= 0 || quantity <= 0)
                throw new InvalidOperationException("Lütfen parça ve adet seçiniz.");

            PartReadDto? part = await _partManager.GetByIdAsync(partId);
            if (part == null)
                throw new InvalidOperationException("Parça bulunamadı.");

            await _repairItemManager.CreateAsync(new RepairItemCreateDto
            {
                RepairId = repairId,
                PartId = partId,
                Quantity = quantity
            });
        }

        public async Task RemoveRepairItemAsync(int repairItemId, int repairId, RepairUpdateDto repairDto)
        {
            repairDto.Id = repairId;
            await SaveRepairFormAsync(repairDto);

            await _repairItemManager.DeleteAsync(new RepairItemDeleteDto { Id = repairItemId });
        }

        public async Task SaveRepairFormAsync(RepairUpdateDto dto)
        {
            RepairReadDto? existing = await _repairManager.GetByIdAsync(dto.Id);
            if (existing == null) return;

            // Preserve existing sensitive fields if not provided in the update DTO
            if (string.IsNullOrEmpty(dto.DevicePassword))
                dto.DevicePassword = existing.DevicePassword;
            if (string.IsNullOrEmpty(dto.FaultDescription))
                dto.FaultDescription = existing.FaultDescription;
            if (string.IsNullOrEmpty(dto.FrontPhotoUrl))
                dto.FrontPhotoUrl = existing.FrontPhotoUrl;
            if (string.IsNullOrEmpty(dto.BackPhotoUrl))
                dto.BackPhotoUrl = existing.BackPhotoUrl;
            if (dto.CustomerId <= 0)
                dto.CustomerId = existing.CustomerId;

            await _repairManager.UpdateAsync(dto);
        }

        public async Task CancelRepairAsync(int repairId, string cancellationReason)
        {
            RepairReadDto? repair = await _repairManager.GetByIdAsync(repairId);
            if (repair == null)
                throw new KeyNotFoundException($"Tamir kaydı bulunamadı. Id: {repairId}");

            if (repair.RepairStatus == RepairStatus.Delivered || repair.RepairStatus == RepairStatus.Cancelled)
                throw new InvalidOperationException("Teslim edilmiş veya zaten iptal edilmiş tamir kaydı iptal edilemez.");

            // Snapshot before cancel for audit
            PaymentStatus previousPaymentStatus = repair.PaymentStatus;
            decimal reversedAmount = repair.RepairPrice + repair.VatAmount + repair.CommissionAmount;

            // Stok iadesi RepairManager.CancelAsync içinde yapılır.
            // Burada tekrar yapılMAZ — çift iade hatasını önlemek için.
            await _repairManager.CancelAsync(repairId, cancellationReason);

            // Audit log
            bool hadPayment = previousPaymentStatus != PaymentStatus.Unpaid;
            _logger.LogInformation(
                "Repair cancelled: RepairId={RepairId}, Reason={Reason}, PaymentReversed={PaymentReversed}, PreviousPaymentStatus={PreviousPaymentStatus}, ReversedAmount={ReversedAmount}, PartsCostReturned={PartsCost}",
                repairId, cancellationReason, hadPayment, previousPaymentStatus, hadPayment ? reversedAmount : 0m, repair.TotalCost);
        }

        public async Task<int> CreateQuickPartAsync(int categoryId, string name, int stockQuantity, decimal purchasePrice, decimal salePrice, int? supplierId = null)
        {
            if (categoryId <= 0)
                throw new InvalidOperationException("Kategori seçilmelidir.");
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Parça adı boş bırakılamaz.");

            var dto = new PartCreateDto
            {
                CategoryId = categoryId,
                Name = name.Trim(),
                StockQuantity = stockQuantity,
                PurchasePrice = purchasePrice,
                MinStockLevel = 0
            };

            PartReadDto result = await _partManager.CreateAsync(dto);

            // Create purchase record for initial stock if quantity > 0
            if (stockQuantity > 0)
            {
                var request = new Application.DTOs.Purchase.PurchaseStockRequest
                {
                    SupplierId = supplierId,
                    ItemType = "YedekParca",
                    Notes = "Yeni Parça Tanımlama - İlk Stok",
                    ItemIds = [result.Id],
                    Quantities = [stockQuantity],
                    UnitCosts = [purchasePrice],
                    SalePrices = [0],
                    ItemTypes = ["YedekParca"]
                };

                await _purchaseService.PurchaseStockAsync(request);
            }

            return result.Id;
        }

        public async Task<List<RepairHistoryItemDto>> GetCompletedRepairsAsync(DateTime startDate, DateTime endDate)
        {
            var paidRepairs = await _repairManager.GetPaidInDateRangeAsync(startDate, endDate) ?? [];

            var result = paidRepairs.Select(r => new RepairHistoryItemDto
            {
                Id = r.Id,
                CompletedDate = r.PaymentDate ?? r.CompletedDate ?? r.CreatedDate,
                BrandName = r.DeviceBrandName ?? "Bilinmiyor",
                ModelName = r.DeviceModelName ?? "Bilinmiyor",
                CustomerName = r.CustomerName,
                CustomerPhone = r.CustomerPhone,
                TotalCost = r.TotalCost,
                TotalProfit = r.TotalProfit,
                VatAmount = r.VatAmount,
                CommissionAmount = r.CommissionAmount,
                WarrantyDays = r.WarrantyDays,
                TotalRevenue = r.RepairPrice,
                PaymentStatus = r.PaymentStatus
            }).OrderByDescending(x => x.CompletedDate).ToList();

            return result;
        }

        public async Task<DeviceBrandReadDto> CreateQuickBrandAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Marka adı boş bırakılamaz.");

            var dto = new DeviceBrandCreateDto
            {
                Name = name.Trim()
            };

            return await _deviceBrandManager.CreateAsync(dto);
        }

        public async Task<DeviceModelReadDto> CreateQuickModelAsync(int brandId, string name)
        {
            if (brandId <= 0)
                throw new InvalidOperationException("Geçerli bir marka seçilmelidir.");
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Model adı boş bırakılamaz.");

            var dto = new DeviceModelCreateDto
            {
                BrandId = brandId,
                Name = name.Trim()
            };

            return await _deviceModelManager.CreateAsync(dto);
        }

        public async Task<int> QuickPurchasePartAsync(int partId, int quantity, decimal purchasePrice, int? supplierId = null)
        {
            if (partId <= 0)
                throw new InvalidOperationException("Geçerli bir parça seçilmelidir.");
            if (quantity <= 0)
                throw new InvalidOperationException("Adet 0'dan büyük olmalıdır.");
            if (purchasePrice < 0)
                throw new InvalidOperationException("Alış fiyatı negatif olamaz.");

            PartReadDto? part = await _partManager.GetByIdAsync(partId);
            if (part == null)
                throw new InvalidOperationException("Parça bulunamadı.");

            var request = new Application.DTOs.Purchase.PurchaseStockRequest
            {
                SupplierId = supplierId,
                ItemType = "YedekParca",
                Notes = "Hızlı Parça Alımı",
                ItemIds = [partId],
                Quantities = [quantity],
                UnitCosts = [purchasePrice],
                SalePrices = [part.SalePrice],  // Assuming it has SalePrice, actually parts might not have SalePrice, let's just pass 0 or not pass it
                ItemTypes = ["YedekParca"]
            };

            var result = await _purchaseService.PurchaseStockAsync(request);
            if (!result.Success)
            {
                throw new InvalidOperationException("Hızlı alım işlemi başarısız oldu: " + result.Message);
            }

            // We need to fetch the updated part to return its current stock
            // Because PurchaseStockAsync updates it via PartManager.
            var updatedPart = await _partManager.GetByIdAsync(partId);
            return updatedPart?.StockQuantity ?? (part.StockQuantity + quantity);
        }
    }
}
