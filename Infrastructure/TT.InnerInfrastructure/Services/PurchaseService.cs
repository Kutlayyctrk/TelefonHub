using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Part;
using TT.Application.DTOs.PartCategory;
using TT.Application.DTOs.Purchase;
using TT.Application.DTOs.Supplier;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Services
{
    public class PurchaseService : IPurchaseService
    {
        private readonly IDeviceManager _deviceManager;
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDeviceModelManager _modelManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IAccessoryCategoryManager _accCategoryManager;
        private readonly IPartManager _partManager;
        private readonly IPartCategoryManager _partCategoryManager;
        private readonly ISupplierManager _supplierManager;
        private readonly ICustomerManager _customerManager;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ITenantResolver _tenantResolver;
        private readonly ILogger<PurchaseService> _logger;

        public PurchaseService(
            IDeviceManager deviceManager,
            IDeviceBrandManager brandManager,
            IDeviceModelManager modelManager,
            IAccessoryManager accessoryManager,
            IAccessoryCategoryManager accCategoryManager,
            IPartManager partManager,
            IPartCategoryManager partCategoryManager,
            ISupplierManager supplierManager,
            ICustomerManager customerManager,
            IPurchaseRepository purchaseRepository,
            IDeviceRepository deviceRepository,
            IUnitOfWork unitOfWork,
            ITenantResolver tenantResolver,
            ILogger<PurchaseService> logger)
        {
            _deviceManager = deviceManager;
            _brandManager = brandManager;
            _modelManager = modelManager;
            _accessoryManager = accessoryManager;
            _accCategoryManager = accCategoryManager;
            _partManager = partManager;
            _partCategoryManager = partCategoryManager;
            _supplierManager = supplierManager;
            _customerManager = customerManager;
            _purchaseRepository = purchaseRepository;
            _deviceRepository = deviceRepository;
            _unitOfWork = unitOfWork;
            _tenantResolver = tenantResolver;
            _logger = logger;
        }

        public async Task<PurchaseIndexModel> GetIndexModelAsync(int daysFilter = 3)
        {
            IEnumerable<Purchase> allPurchases = await _purchaseRepository.GetAllAsync();
            var validPurchases = allPurchases.Where(p => p.Status != DataStatus.Passive).ToList();

            // 1. Ödenmemiş Vadeli Alımlar (iptal edilmemiş olanlar)
            var unpaidDeferredPurchases = validPurchases
                .Where(p => p.IsDeferred && !p.IsPaid && !p.IsCancelled)
                .OrderBy(p => p.DueDate ?? DateTime.MaxValue)
                .ToList();

            // Load PurchaseItems for USD deferred (unpaid) purchases
            foreach (var p in unpaidDeferredPurchases.Where(p => p.Currency == "USD"))
            {
                Purchase? full = await _purchaseRepository.GetByIdWithItemsAsync(p.Id);
                if (full != null)
                    p.PurchaseItems = full.PurchaseItems;
            }

            // 2. Normal/Tüm Alımlar (iptal edilmemiş, ödenmemiş vadeli olmayanlar ve son X gündeki her şey)
            DateTime filterDate = DateTime.UtcNow.AddDays(-daysFilter);
            var recentPurchases = validPurchases
                .Where(p => p.CreatedDate >= filterDate && !(p.IsDeferred && !p.IsPaid) && !p.IsCancelled)
                .OrderByDescending(p => p.CreatedDate)
                .ToList();

            // 3. İptal Edilen Alımlar (son X gün filtresi ile)
            var cancelledPurchases = validPurchases
                .Where(p => p.IsCancelled && p.CancelledAt >= filterDate)
                .OrderByDescending(p => p.CancelledAt)
                .ToList();

            IEnumerable<SupplierReadDto> suppliers = await _supplierManager.GetAllAsync();
            Dictionary<int, string> supplierDict = suppliers.ToDictionary(s => s.Id, s => s.CompanyName);

            return new PurchaseIndexModel
            {
                UnpaidDeferredPurchases = unpaidDeferredPurchases,
                Purchases = recentPurchases,
                CancelledPurchases = cancelledPurchases,
                SupplierNames = supplierDict,
                DaysFilter = daysFilter
            };
        }

        public async Task MarkAsPaidAsync(int id)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdAsync(id);
            if (purchase != null)
            {
                purchase.IsPaid = true;
                purchase.UpdatedDate = DateTime.UtcNow;
                _purchaseRepository.Update(purchase);
                await _unitOfWork.CommitAsync();
            }
        }

        public async Task<PurchaseCreateModel> GetCreateModelAsync()
        {
            IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync() ?? [];
            IEnumerable<DeviceModelReadDto> models = await _modelManager.GetAllAsync() ?? [];
            IEnumerable<SupplierReadDto> suppliers = await _supplierManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryCategoryReadDto> accCategories = await _accCategoryManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync() ?? [];
            IEnumerable<PartCategoryReadDto> partCategories = await _partCategoryManager.GetAllAsync() ?? [];
            IEnumerable<PartReadDto> parts = await _partManager.GetAllAsync() ?? [];

            return new PurchaseCreateModel
            {
                Brands = brands,
                Models = models,
                Suppliers = suppliers,
                AccCategories = accCategories,
                Accessories = accessories,
                PartCategories = partCategories,
                Parts = parts
            };
        }

        public async Task<PurchaseDeviceResult> PurchaseDeviceAsync(PurchaseDeviceRequest request)
        {
            bool isUsdDeferred = request.Currency == "USD" && request.IsDeferred;
            bool isUsdImmediate = request.Currency == "USD" && !request.IsDeferred && request.ExchangeRate.HasValue;
            decimal tlPurchasePrice = request.PurchasePrice;
            decimal? tlSalePrice = request.SalePrice;

            if (isUsdImmediate)
            {
                tlPurchasePrice = request.PurchasePrice * request.ExchangeRate!.Value;
                if (request.SalePrice.HasValue)
                {
                    tlSalePrice = request.SalePrice.Value * request.ExchangeRate.Value;
                    request.DeviceDto.SalePrice = tlSalePrice.Value;
                }
                request.DeviceDto.PurchasePrice = tlPurchasePrice;
            }
            else if (isUsdDeferred)
            {
                request.DeviceDto.PurchasePrice = 0;
            }

            // Handle customer creation for seller
            int? resolvedCustomerId = null;
            if (!string.IsNullOrWhiteSpace(request.CustomerName) && !string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                var customer = await _customerManager.GetOrCreateAsync(request.CustomerName, request.CustomerPhone);
                resolvedCustomerId = customer.Id;
            }

            // Populate Seller Info from Request
            request.DeviceDto.SellerId = resolvedCustomerId;
            request.DeviceDto.SellerName = request.CustomerName;
            request.DeviceDto.SellerPhone = request.CustomerPhone;
            request.DeviceDto.SellerIdNumber = request.CustomerIdNumber;

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Link Device to Purchase
                DeviceReadDto createdDevice = await _deviceManager.CreateAsync(request.DeviceDto);
                Device? device = await _deviceRepository.GetByIdAsync(createdDevice.Id);
                if (device != null)
                {
                    Purchase purchase = new Purchase
                    {
                        TenantId = _tenantResolver.GetCurrentTenantId(),
                        PurchaseType = "Cihaz",
                        CustomerId = resolvedCustomerId,
                        Notes = request.Notes,
                        ItemCount = 1,
                        TotalQuantity = 1,
                        TotalAmount = isUsdDeferred ? 0 : (isUsdImmediate ? tlPurchasePrice : request.PurchasePrice),
                        IsDeferred = request.IsDeferred,
                        DueDate = request.IsDeferred ? request.DueDate : null,
                        IsPaid = !request.IsDeferred,
                        Currency = request.Currency ?? "TL",
                        ExchangeRate = isUsdImmediate ? request.ExchangeRate : null,
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };
                    await _purchaseRepository.AddAsync(purchase);
                    await _unitOfWork.CommitAsync();

                    device.PurchaseId = purchase.Id;
                    if (isUsdDeferred) device.PurchasePrice = 0;
                    else if (isUsdImmediate) device.PurchasePrice = tlPurchasePrice;
                    _deviceRepository.Update(device);
                    
                    // Add PurchaseItem
                    PurchaseItem item = new PurchaseItem
                    {
                        TenantId = _tenantResolver.GetCurrentTenantId(),
                        PurchaseId = purchase.Id,
                        ItemType = "Device",
                        ItemId = device.Id,
                        Quantity = 1,
                        UnitPrice = request.PurchasePrice,
                        TotalPrice = isUsdDeferred ? request.PurchasePrice : (isUsdImmediate ? tlPurchasePrice : request.PurchasePrice),
                        Currency = request.Currency ?? "TL",
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };
                    purchase.PurchaseItems.Add(item);
                    await _unitOfWork.CommitAsync();
                }

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            string symbol = request.Currency == "USD" ? "$" : "₺";
            string message = isUsdImmediate
                ? $"2. el cihaz başarıyla envantere eklendi. Alış: ${request.PurchasePrice:N2} (Kur: {request.ExchangeRate:N4} → ₺{tlPurchasePrice:N2})"
                : $"2. el cihaz başarıyla envantere eklendi. Alış: {symbol}{request.PurchasePrice:N2}";

            return new PurchaseDeviceResult
            {
                Success = true,
                Message = message
            };
        }

        public async Task<PurchaseDeviceResult> PurchaseNewDeviceAsync(PurchaseNewDeviceRequest request)
        {
            // Existing logic maintained...
            bool isUsdDeferred = request.Currency == "USD" && request.IsDeferred;
            bool isUsdImmediate = request.Currency == "USD" && !request.IsDeferred && request.ExchangeRate.HasValue;
            decimal tlPurchasePrice = request.PurchasePrice;
            decimal? tlSalePrice = request.SalePrice;

            if (isUsdImmediate)
            {
                tlPurchasePrice = request.PurchasePrice * request.ExchangeRate!.Value;
                if (request.SalePrice.HasValue)
                {
                    tlSalePrice = request.SalePrice.Value * request.ExchangeRate.Value;
                }
            }

            // Handle customer creation for seller (optional for new device)
            int? resolvedCustomerId = null;
            if (!string.IsNullOrWhiteSpace(request.CustomerName) && !string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                var customer = await _customerManager.GetOrCreateAsync(request.CustomerName, request.CustomerPhone);
                resolvedCustomerId = customer.Id;
            }

            DeviceCreateDto createDto = new DeviceCreateDto
            {
                BrandId = request.BrandId,
                ModelId = request.ModelId,
                IMEI = !string.IsNullOrWhiteSpace(request.IMEI) ? request.IMEI : null,
                Condition = "Sıfır",
                Category = request.Category,
                Origin = request.Origin,
                PurchasePrice = isUsdDeferred ? 0 : (isUsdImmediate ? tlPurchasePrice : request.PurchasePrice),
                SalePrice = tlSalePrice.HasValue ? tlSalePrice.Value : 0,
                IsSecondHand = false,
                Storage = request.Storage,
                SellerId = resolvedCustomerId,
                SellerName = request.CustomerName,
                SellerPhone = request.CustomerPhone,
                SellerIdNumber = request.CustomerIdNumber,
                Color = request.Color
            };

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                DeviceReadDto createdDevice = await _deviceManager.CreateAsync(createDto);

                Purchase purchase = new Purchase
                {
                    TenantId = _tenantResolver.GetCurrentTenantId(),
                    PurchaseType = "SıfırCihaz",
                    CustomerId = resolvedCustomerId,
                    Notes = request.Notes,
                    ItemCount = 1,
                    TotalQuantity = 1,
                    TotalAmount = isUsdDeferred ? 0 : (isUsdImmediate ? Math.Round(tlPurchasePrice, 2) : request.PurchasePrice),
                    IsDeferred = request.IsDeferred,
                    DueDate = request.IsDeferred ? request.DueDate : null,
                    IsPaid = !request.IsDeferred,
                    Currency = request.Currency ?? "TL",
                    ExchangeRate = isUsdImmediate ? request.ExchangeRate : null,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };
                await _purchaseRepository.AddAsync(purchase);
                await _unitOfWork.CommitAsync();

                // Link Device to Purchase
                Device? device = await _deviceRepository.GetByIdAsync(createdDevice.Id);
                if (device != null)
                {
                    device.PurchaseId = purchase.Id;
                    _deviceRepository.Update(device);

                    PurchaseItem item = new PurchaseItem
                    {
                        TenantId = _tenantResolver.GetCurrentTenantId(),
                        PurchaseId = purchase.Id,
                        ItemType = "Device",
                        ItemId = device.Id,
                        Quantity = 1,
                        UnitPrice = request.PurchasePrice,
                        TotalPrice = isUsdDeferred ? request.PurchasePrice : (isUsdImmediate ? Math.Round(tlPurchasePrice, 2) : request.PurchasePrice),
                        Currency = request.Currency ?? "TL",
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };
                    purchase.PurchaseItems.Add(item);
                    await _unitOfWork.CommitAsync();
                }

                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            string symbol = request.Currency == "USD" ? "$" : "₺";
            string message = isUsdImmediate
                ? $"Sıfır cihaz başarıyla envantere eklendi. Alış: ${request.PurchasePrice:N2} (Kur: {request.ExchangeRate:N4} → ₺{tlPurchasePrice:N2})"
                : $"Sıfır cihaz başarıyla envantere eklendi. Alış: {symbol}{request.PurchasePrice:N2}";

            return new PurchaseDeviceResult
            {
                Success = true,
                Message = message
            };
        }

        public async Task<PurchaseDeviceResult> PurchaseBulkDeviceAsync(PurchaseBulkDeviceRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
                throw new Exception("En az bir cihaz eklemelisiniz.");

            bool isUsdDeferred = request.Currency == "USD" && request.IsDeferred;
            bool isUsdImmediate = request.Currency == "USD" && !request.IsDeferred && request.ExchangeRate.HasValue;

            // Handle customer creation for seller
            int? resolvedCustomerId = null;
            if (!string.IsNullOrWhiteSpace(request.CustomerName) && !string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                var customer = await _customerManager.GetOrCreateAsync(request.CustomerName, request.CustomerPhone, request.CustomerEmail);
                resolvedCustomerId = customer.Id;
            }

            decimal totalAmountTl = 0;
            if (!isUsdDeferred)
            {
                foreach (var item in request.Items)
                {
                    decimal itemPurchasePrice = item.DeviceDto.PurchasePrice;
                    if (isUsdImmediate)
                        itemPurchasePrice *= request.ExchangeRate!.Value;
                    totalAmountTl += itemPurchasePrice;
                }
            }

            await _unitOfWork.BeginTransactionAsync();
            List<int> createdDeviceIds = new();
            int purchaseId = 0;
            try
            {
                Purchase purchase = new Purchase
                {
                    TenantId = _tenantResolver.GetCurrentTenantId(),
                    PurchaseType = "Cihaz",
                    CustomerId = resolvedCustomerId,
                    Notes = request.Notes,
                    ItemCount = request.Items.Count,
                    TotalQuantity = request.Items.Count,
                    TotalAmount = Math.Round(totalAmountTl, 2),
                    IsDeferred = request.IsDeferred,
                    DueDate = request.IsDeferred ? request.DueDate : null,
                    IsPaid = !request.IsDeferred,
                    Currency = request.Currency ?? "TL",
                    ExchangeRate = isUsdImmediate ? request.ExchangeRate : null,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };

                await _purchaseRepository.AddAsync(purchase);
                await _unitOfWork.CommitAsync();
                purchaseId = purchase.Id;

                foreach (var item in request.Items)
                {
                    decimal origPurchasePrice = item.DeviceDto.PurchasePrice;
                    decimal itemTlPurchasePrice = isUsdImmediate ? (origPurchasePrice * request.ExchangeRate!.Value) : origPurchasePrice;
                    
                    if (isUsdDeferred) item.DeviceDto.PurchasePrice = 0;
                    else if (isUsdImmediate) item.DeviceDto.PurchasePrice = itemTlPurchasePrice;

                    // Set Seller info
                    item.DeviceDto.SellerId = resolvedCustomerId;
                    item.DeviceDto.SellerName = request.CustomerName;
                    item.DeviceDto.SellerPhone = request.CustomerPhone;
                    item.DeviceDto.SellerIdNumber = request.CustomerIdNumber;
                    item.DeviceDto.SellerAddress = request.CustomerAddress;

                    // Handle sale price TL conversion if USD immediate
                    if (isUsdImmediate && item.DeviceDto.SalePrice > 0)
                        item.DeviceDto.SalePrice *= request.ExchangeRate!.Value;

                    DeviceReadDto createdDevice = await _deviceManager.CreateAsync(item.DeviceDto);
                    createdDeviceIds.Add(createdDevice.Id);
                    
                    Device? device = await _deviceRepository.GetByIdAsync(createdDevice.Id);
                    if (device != null)
                    {
                        device.PurchaseId = purchase.Id;
                        _deviceRepository.Update(device);

                        PurchaseItem pItem = new PurchaseItem
                        {
                            TenantId = _tenantResolver.GetCurrentTenantId(),
                            PurchaseId = purchase.Id,
                            ItemType = "Device",
                            ItemId = device.Id,
                            Quantity = 1,
                            UnitPrice = origPurchasePrice, // Original currency price
                            TotalPrice = isUsdDeferred ? origPurchasePrice : Math.Round(itemTlPurchasePrice, 2),
                            Currency = request.Currency ?? "TL",
                            CreatedDate = DateTime.UtcNow,
                            Status = DataStatus.Inserted
                        };
                        purchase.PurchaseItems.Add(pItem);
                    }
                }

                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            return new PurchaseDeviceResult
            {
                Success = true,
                Message = $"{request.Items.Count} adet 2. el cihaz başarıyla envantere eklendi.",
                PurchaseId = purchaseId,
                DeviceIds = createdDeviceIds
            };
        }

        public async Task<PurchaseDeviceResult> PurchaseBulkNewDeviceAsync(PurchaseBulkNewDeviceRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
                throw new Exception("En az bir cihaz eklemelisiniz.");

            bool isUsdDeferred = request.Currency == "USD" && request.IsDeferred;
            bool isUsdImmediate = request.Currency == "USD" && !request.IsDeferred && request.ExchangeRate.HasValue;

            // Handle customer creation for seller (optional for new device)
            int? resolvedCustomerId = null;
            if (!string.IsNullOrWhiteSpace(request.CustomerName) && !string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                var customer = await _customerManager.GetOrCreateAsync(request.CustomerName, request.CustomerPhone, request.CustomerEmail);
                resolvedCustomerId = customer.Id;
            }

            decimal totalAmountTl = 0;
            if (!isUsdDeferred)
            {
                foreach (var item in request.Items)
                {
                    decimal itemPurchasePrice = item.PurchasePrice;
                    if (isUsdImmediate)
                        itemPurchasePrice *= request.ExchangeRate!.Value;
                    totalAmountTl += itemPurchasePrice;
                }
            }

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                Purchase purchase = new Purchase
                {
                    TenantId = _tenantResolver.GetCurrentTenantId(),
                    PurchaseType = "SıfırCihaz",
                    CustomerId = resolvedCustomerId,
                    Notes = request.Notes,
                    ItemCount = request.Items.Count,
                    TotalQuantity = request.Items.Count,
                    TotalAmount = Math.Round(totalAmountTl, 2),
                    IsDeferred = request.IsDeferred,
                    DueDate = request.IsDeferred ? request.DueDate : null,
                    IsPaid = !request.IsDeferred,
                    Currency = request.Currency ?? "TL",
                    ExchangeRate = isUsdImmediate ? request.ExchangeRate : null,
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };
                await _purchaseRepository.AddAsync(purchase);
                await _unitOfWork.CommitAsync();

                foreach (var item in request.Items)
                {
                    decimal itemTlPurchasePrice = isUsdImmediate ? (item.PurchasePrice * request.ExchangeRate!.Value) : item.PurchasePrice;
                    decimal itemTlSalePrice = (isUsdImmediate && item.SalePrice.HasValue) ? (item.SalePrice.Value * request.ExchangeRate!.Value) : (item.SalePrice ?? 0);

                    DeviceCreateDto createDto = new DeviceCreateDto
                    {
                        BrandId = item.BrandId,
                        ModelId = item.ModelId,
                        IMEI = !string.IsNullOrWhiteSpace(item.IMEI) ? item.IMEI : null,
                        Condition = "Sıfır",
                        Category = item.Category,
                        Origin = item.Origin,
                        PurchasePrice = isUsdDeferred ? 0 : Math.Round(itemTlPurchasePrice, 2),
                        SalePrice = Math.Round(itemTlSalePrice, 2),
                        IsSecondHand = false,
                        Storage = item.Storage,
                        SellerId = resolvedCustomerId,
                        SellerName = request.CustomerName,
                        SellerPhone = request.CustomerPhone,
                        SellerIdNumber = request.CustomerIdNumber,
                        Color = item.Color,
                        HasWarranty = item.HasWarranty,
                        WarrantyEndDate = item.WarrantyEndDate
                    };

                    DeviceReadDto createdDevice = await _deviceManager.CreateAsync(createDto);
                    
                    Device? device = await _deviceRepository.GetByIdAsync(createdDevice.Id);
                    if (device != null)
                    {
                        device.PurchaseId = purchase.Id;
                        _deviceRepository.Update(device);

                        PurchaseItem pItem = new PurchaseItem
                        {
                            TenantId = _tenantResolver.GetCurrentTenantId(),
                            PurchaseId = purchase.Id,
                            ItemType = "Device",
                            ItemId = device.Id,
                            Quantity = 1,
                            UnitPrice = item.PurchasePrice,
                            TotalPrice = isUsdDeferred ? item.PurchasePrice : Math.Round(itemTlPurchasePrice, 2),
                            Currency = request.Currency ?? "TL",
                            CreatedDate = DateTime.UtcNow,
                            Status = DataStatus.Inserted
                        };
                        purchase.PurchaseItems.Add(pItem);
                    }
                }

                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            return new PurchaseDeviceResult
            {
                Success = true,
                Message = $"{request.Items.Count} adet sıfır cihaz başarıyla envantere eklendi."
            };
        }

        public async Task<int> GetUpcomingPaymentCountAsync(int days = 7)
        {
            DateTime today = DateTime.UtcNow.Date;
            DateTime endDate = today.AddDays(days);
            return await _purchaseRepository.CountAsync(p =>
                p.IsDeferred &&
                !p.IsPaid &&
                !p.IsCancelled &&
                p.DueDate.HasValue &&
                
                p.DueDate.Value.Date <= endDate);
        }

        public async Task<PurchaseStockResult> PurchaseStockAsync(PurchaseStockRequest request)
        {
            int updatedCount = 0;
            decimal grandTotal = 0;
            bool isUsdDeferred = request.Currency == "USD" && request.IsDeferred;
            bool isUsdImmediate = request.Currency == "USD" && !request.IsDeferred && request.ExchangeRate.HasValue;
            decimal exchangeRate = (isUsdImmediate ? (request.ExchangeRate ?? 0) : 0);

            int[]? itemIds = request.ItemIds;
            int[]? quantities = request.Quantities;
            decimal[]? unitCosts = request.UnitCosts;
            decimal[]? salePrices = request.SalePrices;
            string? itemType = request.ItemType;

            string[]? perItemTypes = request.ItemTypes;

            if (itemIds != null && itemIds.Length > 0)
            {
                for (int i = 0; i < itemIds.Length; i++)
                {
                    int itemId = itemIds[i];
                    int qty = quantities?.Length > i ? quantities[i] : 0;
                    decimal cost = unitCosts?.Length > i ? unitCosts[i] : 0;
                    string currentItemType = perItemTypes?.Length > i ? perItemTypes[i] : (itemType ?? "");

                    if (qty <= 0) continue;

                    decimal tlCost = isUsdImmediate ? cost * exchangeRate : cost;

                    if (currentItemType == "Aksesuar")
                    {
                        AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(itemId);
                        if (acc != null)
                        {
                            int totalQty = acc.StockQuantity + qty;
                            decimal weightedAvg = acc.PurchasePrice;

                            if ((request.Currency == "TL" || isUsdImmediate) && totalQty > 0)
                            {
                                weightedAvg = ((acc.StockQuantity * acc.PurchasePrice) + (qty * tlCost)) / totalQty;
                            }

                            decimal newSalePrice = acc.SalePrice;
                            decimal requestedSalePrice = salePrices?.Length > i ? salePrices[i] : 0;
                            if (requestedSalePrice > 0)
                                newSalePrice = requestedSalePrice;

                            AccessoryUpdateDto updateDto = new AccessoryUpdateDto
                            {
                                Id = acc.Id,
                                CategoryId = acc.CategoryId,
                                Name = acc.Name,
                                Description = acc.Description,
                                StockQuantity = totalQty,
                                PurchasePrice = weightedAvg,
                                SalePrice = newSalePrice,
                                MinStockLevel = acc.MinStockLevel
                            };
                            await _accessoryManager.UpdateAsync(updateDto);
                            updatedCount++;
                        }
                    }
                    else
                    {
                        PartReadDto? part = await _partManager.GetByIdAsync(itemId);
                        if (part != null)
                        {
                            int totalQty = part.StockQuantity + qty;
                            decimal weightedAvg = part.PurchasePrice;

                            if ((request.Currency == "TL" || isUsdImmediate) && totalQty > 0)
                            {
                                weightedAvg = ((part.StockQuantity * part.PurchasePrice) + (qty * tlCost)) / totalQty;
                            }

                            PartUpdateDto updateDto = new PartUpdateDto
                            {
                                Id = part.Id,
                                CategoryId = part.CategoryId,
                                Name = part.Name,
                                StockQuantity = totalQty,
                                PurchasePrice = weightedAvg,
                                MinStockLevel = part.MinStockLevel
                            };
                            await _partManager.UpdateAsync(updateDto);
                            updatedCount++;
                        }
                    }

                    grandTotal += qty * cost;
                }
            }

            int[]? deviceBrandIds = request.DeviceBrandIds;
            int[]? deviceModelIds = request.DeviceModelIds;
            string[]? deviceCategories = request.DeviceCategories;
            string[]? deviceCustomModelNames = request.DeviceCustomModelNames;
            int[]? deviceQuantities = request.DeviceQuantities;
            decimal[]? deviceUnitCosts = request.DeviceUnitCosts;
            string[]? deviceStorages = request.DeviceStorages;

            List<(int DeviceId, decimal UnitCost)> createdDevices = new List<(int, decimal)>();

            if (deviceBrandIds != null && deviceBrandIds.Length > 0)
            {
                for (int i = 0; i < deviceBrandIds.Length; i++)
                {
                    int brandId = deviceBrandIds[i];
                    int modelId = deviceModelIds?.Length > i ? deviceModelIds[i] : 0;
                    string category = deviceCategories?.Length > i ? deviceCategories[i] : "Telefon";
                    string? customModelName = deviceCustomModelNames?.Length > i ? deviceCustomModelNames[i] : null;
                    int qty = deviceQuantities?.Length > i ? deviceQuantities[i] : 1;
                    decimal cost = deviceUnitCosts?.Length > i ? deviceUnitCosts[i] : 0;
                    string? storage = deviceStorages?.Length > i ? deviceStorages[i] : null;
                    if (string.IsNullOrWhiteSpace(storage)) storage = null;

                    if (qty <= 0) continue;

                    for (int j = 0; j < qty; j++)
                    {
                        DeviceCreateDto createDto = new DeviceCreateDto
                        {
                            BrandId = brandId,
                            ModelId = modelId > 0 ? modelId : null,
                            IMEI = "",
                            Condition = "Sıfır",
                            Category = category,
                            CustomModelName = !string.IsNullOrWhiteSpace(customModelName) ? customModelName : null,
                            PurchasePrice = isUsdDeferred ? 0 : (isUsdImmediate ? (cost * exchangeRate) : cost),
                            SalePrice = 0,
                            IsSecondHand = false,
                            Storage = storage
                        };
                        DeviceReadDto createdDevice = await _deviceManager.CreateAsync(createDto);
                        createdDevices.Add((createdDevice.Id, cost));
                    }

                    updatedCount += qty;
                    grandTotal += qty * cost;
                }
            }

            if (updatedCount == 0)
            {
                return new PurchaseStockResult
                {
                    Success = false,
                    Message = "En az bir ürün eklemelisiniz."
                };
            }

            int totalQtySum = 0;
            if (itemIds != null)
                for (int i = 0; i < itemIds.Length; i++)
                    totalQtySum += quantities?.Length > i ? quantities[i] : 0;
            if (deviceQuantities != null)
                for (int i = 0; i < deviceQuantities.Length; i++)
                    totalQtySum += deviceQuantities[i];

            decimal tlGrandTotal = isUsdImmediate ? grandTotal * exchangeRate : grandTotal;

            // Determine purchase type - if mixed items, use "Karma"
            string purchaseType = itemType ?? "Stok";
            bool hasStockItems = itemIds != null && itemIds.Length > 0;
            bool hasDevices = deviceBrandIds != null && deviceBrandIds.Length > 0;
            if (hasStockItems && hasDevices)
                purchaseType = "Karma";
            else if (hasStockItems && perItemTypes != null)
            {
                var distinctTypes = perItemTypes.Where(t => !string.IsNullOrEmpty(t)).Distinct().ToArray();
                if (distinctTypes.Length > 1 || (distinctTypes.Length == 1 && hasDevices))
                    purchaseType = "Karma";
                else if (distinctTypes.Length == 1)
                    purchaseType = distinctTypes[0];
            }

            Purchase stockPurchase = new Purchase
            {
                TenantId = _tenantResolver.GetCurrentTenantId(),
                SupplierId = request.SupplierId,
                PurchaseType = purchaseType,
                InvoiceNumber = request.InvoiceNumber,
                Notes = request.Notes,
                ItemCount = updatedCount,
                TotalQuantity = totalQtySum,
                TotalAmount = isUsdDeferred ? 0 : tlGrandTotal,
                IsDeferred = request.IsDeferred,
                DueDate = request.IsDeferred ? request.DueDate : null,
                IsPaid = !request.IsDeferred,
                Currency = request.Currency ?? "TL",
                ExchangeRate = isUsdImmediate ? request.ExchangeRate : null,
                CreatedDate = DateTime.UtcNow,
                Status = DataStatus.Inserted
            };
            await _purchaseRepository.AddAsync(stockPurchase);
            await _unitOfWork.CommitAsync();

            // Save PurchaseItems
            if (itemIds != null && itemIds.Length > 0)
            {
                for (int i = 0; i < itemIds.Length; i++)
                {
                    int qty = quantities?.Length > i ? quantities[i] : 0;
                    decimal cost = unitCosts?.Length > i ? unitCosts[i] : 0;
                    string currentItemType = perItemTypes?.Length > i ? perItemTypes[i] : (itemType ?? "Stok");
                    if (qty <= 0) continue;

                    PurchaseItem pItem = new PurchaseItem
                    {
                        TenantId = _tenantResolver.GetCurrentTenantId(),
                        PurchaseId = stockPurchase.Id,
                        ItemType = currentItemType,
                        ItemId = itemIds[i],
                        Quantity = qty,
                        UnitPrice = cost,
                        TotalPrice = qty * cost,
                        Currency = request.Currency ?? "TL",
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };
                    stockPurchase.PurchaseItems.Add(pItem);
                }
            }

            // Save PurchaseItems for devices and link Device.PurchaseId
            foreach (var (deviceId, unitCost) in createdDevices)
            {
                Device? device = await _deviceRepository.GetByIdAsync(deviceId);
                if (device != null)
                {
                    device.PurchaseId = stockPurchase.Id;
                    _deviceRepository.Update(device);
                }

                PurchaseItem deviceItem = new PurchaseItem
                {
                    TenantId = _tenantResolver.GetCurrentTenantId(),
                    PurchaseId = stockPurchase.Id,
                    ItemType = "Device",
                    ItemId = deviceId,
                    Quantity = 1,
                    UnitPrice = unitCost,
                    TotalPrice = unitCost,
                    Currency = request.Currency ?? "TL",
                    CreatedDate = DateTime.UtcNow,
                    Status = DataStatus.Inserted
                };
                stockPurchase.PurchaseItems.Add(deviceItem);
            }

            await _unitOfWork.CommitAsync();

            string symbol = request.Currency == "USD" ? "$" : "\u20ba";
            string message = isUsdImmediate
                ? $"{updatedCount} ürün stoğu başarıyla güncellendi. Toplam: ${grandTotal:N2} (Kur: {exchangeRate:N4} \u2192 \u20ba{tlGrandTotal:N2})"
                : $"{updatedCount} ürün stoğu başarıyla güncellendi. Toplam: {symbol}{grandTotal:N2}";

            return new PurchaseStockResult
            {
                Success = true,
                Message = message
            };
        }

        public async Task<Purchase?> GetByIdAsync(int id)
        {
            return await _purchaseRepository.GetByIdFullAsync(id);
        }

        public async Task<Dictionary<int, string>> ResolveItemNamesAsync(ICollection<PurchaseItem> items)
        {
            var result = new Dictionary<int, string>();
            foreach (var item in items)
            {
                if (!item.ItemId.HasValue) continue;
                string name = $"#{item.ItemId}";
                if (item.ItemType == "Aksesuar")
                {
                    var acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                    if (acc != null) name = acc.Name;
                }
                else if (item.ItemType == "YedekParca")
                {
                    var part = await _partManager.GetByIdAsync(item.ItemId.Value);
                    if (part != null) name = part.Name;
                }
                else if (item.ItemType == "Device")
                {
                    var device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                    if (device != null)
                    {
                        string brandName = device.Brand?.Name ?? "";
                        string modelName = device.Model?.Name ?? device.CustomModelName ?? "";
                        name = $"{brandName} {modelName}".Trim();
                        if (string.IsNullOrEmpty(name)) name = $"Cihaz #{item.ItemId}";
                    }
                }
                result[item.Id] = name;
            }
            return result;
        }

        public async Task DeletePurchaseAsync(int id)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdWithItemsAsync(id);
            if (purchase == null) throw new Exception("Alım bulunamadı.");

            // Check if any product in this purchase is already sold
            // Process each item based on its own ItemType (supports mixed/Karma purchases)
            foreach (var item in purchase.PurchaseItems)
            {
                if (item.ItemType == "Device" && item.ItemId.HasValue)
                {
                    Device? device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                    if (device != null && device.IsSold)
                        throw new Exception("Bu alımdaki bir cihaz zaten satılmış olduğu için alım silinemez.");
                    
                    if (device != null)
                    {
                        _deviceRepository.Delete(device);
                    }
                }
                else if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                {
                    AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                    if (acc != null)
                    {
                        if (acc.StockQuantity < item.Quantity)
                            throw new Exception($"{acc.Name} ürününden yeterli stok yok, stoklar zaten kullanılmış olabilir.");
                        
                        AccessoryUpdateDto updateDto = new AccessoryUpdateDto
                        {
                            Id = acc.Id,
                            CategoryId = acc.CategoryId,
                            Name = acc.Name,
                            StockQuantity = acc.StockQuantity - item.Quantity,
                            PurchasePrice = acc.PurchasePrice,
                            SalePrice = acc.SalePrice,
                            MinStockLevel = acc.MinStockLevel
                        };
                        await _accessoryManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                {
                    PartReadDto? part = await _partManager.GetByIdAsync(item.ItemId.Value);
                    if (part != null)
                    {
                        if (part.StockQuantity < item.Quantity)
                            throw new Exception($"{part.Name} ürününden yeterli stok yok.");

                        PartUpdateDto updateDto = new PartUpdateDto
                        {
                            Id = part.Id,
                            CategoryId = part.CategoryId,
                            Name = part.Name,
                            StockQuantity = part.StockQuantity - item.Quantity,
                            PurchasePrice = part.PurchasePrice,
                            MinStockLevel = part.MinStockLevel
                        };
                        await _partManager.UpdateAsync(updateDto);
                    }
                }
            }

            _purchaseRepository.Delete(purchase);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("Purchase {PurchaseId} soft-deleted by user and stocks reverted.", id);
        }

        public async Task CancelPurchaseAsync(int id, string cancellationReason)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdWithItemsAsync(id);
            if (purchase == null) throw new KeyNotFoundException("Alım bulunamadı.");
            if (purchase.IsCancelled) throw new InvalidOperationException("Bu alım zaten iptal edilmiş.");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                List<string> errors = [];

                foreach (var item in purchase.PurchaseItems)
                {
                    if (item.ItemType == "Device" && item.ItemId.HasValue)
                    {
                        try
                        {
                            Device? device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                            if (device != null)
                            {
                                if (device.IsSold)
                                    throw new InvalidOperationException($"Cihaz #{item.ItemId} zaten satılmış olduğu için iptal edilemez.");

                                _deviceRepository.Delete(device);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali sırasında cihaz geri alınamadı: DeviceId={DeviceId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Cihaz #{item.ItemId}: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                    {
                        try
                        {
                            AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                            if (acc != null)
                            {
                                if (acc.StockQuantity < item.Quantity)
                                    throw new InvalidOperationException($"{acc.Name} ürününden yeterli stok yok, stoklar zaten kullanılmış olabilir.");

                                AccessoryUpdateDto updateDto = new AccessoryUpdateDto
                                {
                                    Id = acc.Id,
                                    CategoryId = acc.CategoryId,
                                    Name = acc.Name,
                                    StockQuantity = acc.StockQuantity - item.Quantity,
                                    PurchasePrice = acc.PurchasePrice,
                                    SalePrice = acc.SalePrice,
                                    MinStockLevel = acc.MinStockLevel
                                };
                                await _accessoryManager.UpdateAsync(updateDto);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali sırasında aksesuar stok iadesi yapılamadı: AccessoryId={AccessoryId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Aksesuar #{item.ItemId}: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                    {
                        try
                        {
                            PartReadDto? part = await _partManager.GetByIdAsync(item.ItemId.Value);
                            if (part != null)
                            {
                                if (part.StockQuantity < item.Quantity)
                                    throw new InvalidOperationException($"{part.Name} ürününden yeterli stok yok.");

                                PartUpdateDto updateDto = new PartUpdateDto
                                {
                                    Id = part.Id,
                                    CategoryId = part.CategoryId,
                                    Name = part.Name,
                                    StockQuantity = part.StockQuantity - item.Quantity,
                                    PurchasePrice = part.PurchasePrice,
                                    MinStockLevel = part.MinStockLevel
                                };
                                await _partManager.UpdateAsync(updateDto);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali sırasında yedek parça stok iadesi yapılamadı: PartId={PartId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Yedek Parça #{item.ItemId}: {ex.Message}");
                        }
                    }
                }

                if (errors.Count > 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw new InvalidOperationException($"Alım iptali sırasında hatalar oluştu: {string.Join("; ", errors)}");
                }

                purchase.IsCancelled = true;
                purchase.CancelledAt = DateTime.UtcNow;
                purchase.CancellationReason = cancellationReason;
                purchase.UpdatedDate = DateTime.UtcNow;
                _purchaseRepository.Update(purchase);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation("Purchase cancelled: PurchaseId={PurchaseId}, Reason={Reason}", id, cancellationReason);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task RevertPurchaseCancellationAsync(int id)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdWithItemsAsync(id);
            if (purchase == null) throw new KeyNotFoundException("Alım bulunamadı.");
            if (!purchase.IsCancelled) throw new InvalidOperationException("Bu alım iptal edilmemiş.");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                List<string> errors = [];

                foreach (var item in purchase.PurchaseItems)
                {
                    if (item.ItemType == "Device" && item.ItemId.HasValue)
                    {
                        try
                        {
                            Device? device = await _deviceRepository.GetByIdIncludePassiveAsync(item.ItemId.Value);
                            if (device != null && device.Status == DataStatus.Passive)
                            {
                                device.Status = DataStatus.Updated;
                                device.PassiveDate = null;
                                device.UpdatedDate = DateTime.UtcNow;
                                _deviceRepository.Update(device);
                            }
                            else if (device == null)
                            {
                                errors.Add($"Cihaz #{item.ItemId} bulunamadı, geri getirilemez.");
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali geri çekme sırasında cihaz geri getirilemedi: DeviceId={DeviceId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Cihaz #{item.ItemId}: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                    {
                        try
                        {
                            AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                            if (acc != null)
                            {
                                AccessoryUpdateDto updateDto = new AccessoryUpdateDto
                                {
                                    Id = acc.Id,
                                    CategoryId = acc.CategoryId,
                                    Name = acc.Name,
                                    StockQuantity = acc.StockQuantity + item.Quantity,
                                    PurchasePrice = acc.PurchasePrice,
                                    SalePrice = acc.SalePrice,
                                    MinStockLevel = acc.MinStockLevel
                                };
                                await _accessoryManager.UpdateAsync(updateDto);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali geri çekme sırasında aksesuar stoğu geri eklenemedi: AccessoryId={AccessoryId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Aksesuar #{item.ItemId}: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                    {
                        try
                        {
                            PartReadDto? part = await _partManager.GetByIdAsync(item.ItemId.Value);
                            if (part != null)
                            {
                                PartUpdateDto updateDto = new PartUpdateDto
                                {
                                    Id = part.Id,
                                    CategoryId = part.CategoryId,
                                    Name = part.Name,
                                    StockQuantity = part.StockQuantity + item.Quantity,
                                    PurchasePrice = part.PurchasePrice,
                                    MinStockLevel = part.MinStockLevel
                                };
                                await _partManager.UpdateAsync(updateDto);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Alım iptali geri çekme sırasında yedek parça stoğu geri eklenemedi: PartId={PartId}, PurchaseId={PurchaseId}", item.ItemId, id);
                            errors.Add($"Yedek Parça #{item.ItemId}: {ex.Message}");
                        }
                    }
                }

                if (errors.Count > 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw new InvalidOperationException($"Alım iptali geri çekme sırasında hatalar oluştu: {string.Join("; ", errors)}");
                }

                purchase.IsCancelled = false;
                purchase.CancelledAt = null;
                purchase.CancellationReason = null;
                purchase.UpdatedDate = DateTime.UtcNow;
                _purchaseRepository.Update(purchase);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation("Purchase cancellation reverted: PurchaseId={PurchaseId}", id);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }



        public async Task UpdatePurchaseDetailsAsync(int id, string? invoiceNumber, string? notes, decimal? exchangeRate = null)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdAsync(id);
            if (purchase == null) throw new Exception("Al\u0131m bulunamad\u0131.");

            purchase.InvoiceNumber = invoiceNumber;
            purchase.Notes = notes;
            if (exchangeRate.HasValue)
            {
                purchase.ExchangeRate = exchangeRate;
            }
            purchase.UpdatedDate = DateTime.UtcNow;
            _purchaseRepository.Update(purchase);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("Purchase {PurchaseId} details updated.", id);
        }

        public async Task UpdatePurchaseItemsAsync(int purchaseId, int[] piIds, int[] quantities, decimal[] unitPrices,
            string[]? newTypes = null, int[]? newItemIds = null, int[]? newQuantities = null, decimal[]? newUnitPrices = null)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdFullAsync(purchaseId);
            if (purchase == null) throw new Exception("Alım bulunamadı.");

            if (piIds == null || quantities == null || unitPrices == null)
                throw new Exception("Geçersiz kalem bilgileri.");

            // 1. Deletions: Remove items that are in the DB but not in piIds
            var currentItemIds = purchase.PurchaseItems.Select(pi => pi.Id).ToList();
            var itemsToDelete = purchase.PurchaseItems.Where(pi => !piIds.Contains(pi.Id)).ToList();

            foreach (var item in itemsToDelete)
            {
                // Revert stock for deleted items
                if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                {
                    var acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                    if (acc != null)
                    {
                        var updateDto = new AccessoryUpdateDto
                        {
                            Id = acc.Id,
                            CategoryId = acc.CategoryId,
                            Name = acc.Name,
                            StockQuantity = acc.StockQuantity - item.Quantity,
                            PurchasePrice = acc.PurchasePrice,
                            SalePrice = acc.SalePrice,
                            MinStockLevel = acc.MinStockLevel
                        };
                        await _accessoryManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                {
                    var part = await _partManager.GetByIdAsync(item.ItemId.Value);
                    if (part != null)
                    {
                        var updateDto = new PartUpdateDto
                        {
                            Id = part.Id,
                            CategoryId = part.CategoryId,
                            Name = part.Name,
                            StockQuantity = part.StockQuantity - item.Quantity,
                            PurchasePrice = part.PurchasePrice,
                            MinStockLevel = part.MinStockLevel
                        };
                        await _partManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "Device" && item.ItemId.HasValue)
                {
                    var device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                    if (device != null && !device.IsSold)
                    {
                        _deviceRepository.Delete(device);
                    }
                }
                purchase.PurchaseItems.Remove(item);
            }

            // 2. Updates: Current piIds
            decimal newTotalAmount = 0;
            int newTotalQuantity = 0;

            for (int i = 0; i < piIds.Length; i++)
            {
                int piId = piIds[i];
                int newQty = quantities.Length > i ? quantities[i] : 0;
                decimal newUnitPrice = unitPrices.Length > i ? unitPrices[i] : 0;

                if (newQty < 0) throw new Exception("Adet negatif olamaz.");
                if (newUnitPrice < 0) throw new Exception("Birim fiyat negatif olamaz.");

                PurchaseItem? item = purchase.PurchaseItems.FirstOrDefault(pi => pi.Id == piId);
                if (item == null) continue;

                int oldQty = item.Quantity;
                decimal oldUnitPrice = item.UnitPrice;
                int qtyDiff = newQty - oldQty;

                decimal rate = (purchase.Currency == "USD" && !purchase.IsDeferred && purchase.ExchangeRate.HasValue) ? purchase.ExchangeRate.Value : 1m;
                decimal tlOldPrice = oldUnitPrice * rate;
                decimal tlNewPrice = newUnitPrice * rate;

                if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                {
                    AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                    if (acc != null)
                    {
                        int newStock = acc.StockQuantity + qtyDiff;
                        if (newStock < 0) throw new Exception($"{acc.Name} için yeterli stok yok.");

                        decimal newAvgPrice = acc.PurchasePrice;
                        if (newStock > 0 && purchase.IsPaid)
                        {
                            decimal totalValue = (acc.StockQuantity * acc.PurchasePrice) - (oldQty * tlOldPrice) + (newQty * tlNewPrice);
                            newAvgPrice = totalValue / newStock;
                        }

                        var updateDto = new AccessoryUpdateDto {
                            Id = acc.Id, CategoryId = acc.CategoryId, Name = acc.Name,
                            StockQuantity = newStock, PurchasePrice = newAvgPrice,
                            SalePrice = acc.SalePrice, MinStockLevel = acc.MinStockLevel
                        };
                        await _accessoryManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                {
                    PartReadDto? part = await _partManager.GetByIdAsync(item.ItemId.Value);
                    if (part != null)
                    {
                        int newStock = part.StockQuantity + qtyDiff;
                        if (newStock < 0) throw new Exception($"{part.Name} için yeterli stok yok.");

                        decimal newAvgPrice = part.PurchasePrice;
                        if (newStock > 0 && purchase.IsPaid)
                        {
                            decimal totalValue = (part.StockQuantity * part.PurchasePrice) - (oldQty * tlOldPrice) + (newQty * tlNewPrice);
                            newAvgPrice = totalValue / newStock;
                        }

                        var updateDto = new PartUpdateDto {
                            Id = part.Id, CategoryId = part.CategoryId, Name = part.Name,
                            StockQuantity = newStock, PurchasePrice = newAvgPrice,
                            MinStockLevel = part.MinStockLevel
                        };
                        await _partManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "Device" && item.ItemId.HasValue)
                {
                    Device? device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                    if (device != null)
                    {
                        device.PurchasePrice = tlNewPrice;
                        _deviceRepository.Update(device);
                    }
                }

                item.Quantity = newQty;
                item.UnitPrice = newUnitPrice;
                item.TotalPrice = newQty * newUnitPrice; // Saving USD total inside item
                newTotalAmount += newQty * tlNewPrice; // Adding TL total to overall purchase amount
                newTotalQuantity += newQty;
            }

            // 3. Additions: New items
            if (newTypes != null && newItemIds != null && newQuantities != null && newUnitPrices != null)
            {
                for (int i = 0; i < newTypes.Length; i++)
                {
                    string type = newTypes[i];
                    int itemId = newItemIds[i];
                    int qty = newQuantities[i];
                    decimal uPrice = newUnitPrices[i];

                    if (qty <= 0) continue;

                    decimal rate = (purchase.Currency == "USD" && !purchase.IsDeferred && purchase.ExchangeRate.HasValue) ? purchase.ExchangeRate.Value : 1m;
                    decimal tlUPrice = uPrice * rate;

                    if (type == "Aksesuar")
                    {
                        var acc = await _accessoryManager.GetByIdAsync(itemId);
                        if (acc != null)
                        {
                            int newStock = acc.StockQuantity + qty;
                            decimal newAvg = acc.PurchasePrice;
                            if (purchase.IsPaid)
                                newAvg = ((acc.StockQuantity * acc.PurchasePrice) + (qty * tlUPrice)) / newStock;

                            await _accessoryManager.UpdateAsync(new AccessoryUpdateDto {
                                Id = acc.Id, CategoryId = acc.CategoryId, Name = acc.Name,
                                StockQuantity = newStock, PurchasePrice = newAvg,
                                SalePrice = acc.SalePrice, MinStockLevel = acc.MinStockLevel
                            });
                        }
                    }
                    else if (type == "YedekParca")
                    {
                        var part = await _partManager.GetByIdAsync(itemId);
                        if (part != null)
                        {
                            int newStock = part.StockQuantity + qty;
                            decimal newAvg = part.PurchasePrice;
                            if (purchase.IsPaid)
                                newAvg = ((part.StockQuantity * part.PurchasePrice) + (qty * tlUPrice)) / newStock;

                            await _partManager.UpdateAsync(new PartUpdateDto {
                                Id = part.Id, CategoryId = part.CategoryId, Name = part.Name,
                                StockQuantity = newStock, PurchasePrice = newAvg,
                                MinStockLevel = part.MinStockLevel
                            });
                        }
                    }

                    var newItem = new PurchaseItem
                    {
                        TenantId = _tenantResolver.GetCurrentTenantId(),
                        PurchaseId = purchaseId,
                        ItemType = type,
                        ItemId = itemId,
                        Quantity = qty,
                        UnitPrice = uPrice,
                        TotalPrice = qty * uPrice,
                        Currency = purchase.Currency,
                        CreatedDate = DateTime.UtcNow,
                        Status = DataStatus.Inserted
                    };
                    purchase.PurchaseItems.Add(newItem);
                    newTotalAmount += qty * tlUPrice;
                    newTotalQuantity += qty;
                }
            }

            purchase.TotalQuantity = newTotalQuantity;
            purchase.TotalAmount = newTotalAmount; // TL total
            purchase.ItemCount = purchase.PurchaseItems.Count;
            purchase.UpdatedDate = DateTime.UtcNow;
            _purchaseRepository.Update(purchase);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("Purchase {PurchaseId} items synchronized.", purchaseId);

        }


        public async Task MarkAsPaidWithRateAsync(int id, decimal rate)
        {
            Purchase? purchase = await _purchaseRepository.GetByIdFullAsync(id);
            if (purchase == null) throw new Exception("Alım bulunamadı.");

            if (purchase.Currency != "USD")
            {
                // If it was already TL, just mark as paid (redundant but safe)
                purchase.IsPaid = true;
                await _unitOfWork.CommitAsync();
                return;
            }

            purchase.ExchangeRate = rate;
            purchase.IsPaid = true;

            decimal tlTotal = 0;

            foreach (var item in purchase.PurchaseItems)
            {
                decimal tlUnitPrice = item.UnitPrice * rate;
                item.TotalPrice = item.Quantity * tlUnitPrice;
                tlTotal += item.TotalPrice;

                if (item.ItemType == "Aksesuar" && item.ItemId.HasValue)
                {
                    AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.ItemId.Value);
                    if (acc != null)
                    {
                        decimal weightedAvg;
                        if (acc.StockQuantity > 0)
                        {
                            int oldQty = Math.Max(0, acc.StockQuantity - item.Quantity);
                            if (oldQty <= 0)
                            {
                                // Tüm stok bu alımdan geliyorsa veya stok azalmışsa, doğrudan yeni fiyatı kullan
                                weightedAvg = tlUnitPrice;
                            }
                            else
                            {
                                weightedAvg = ((oldQty * acc.PurchasePrice) + (item.Quantity * tlUnitPrice)) / acc.StockQuantity;
                            }
                        }
                        else
                        {
                            weightedAvg = tlUnitPrice;
                        }
                        
                        AccessoryUpdateDto updateDto = new AccessoryUpdateDto
                        {
                            Id = acc.Id,
                            CategoryId = acc.CategoryId,
                            Name = acc.Name,
                            Description = acc.Description,
                            StockQuantity = acc.StockQuantity,
                            PurchasePrice = Math.Round(weightedAvg, 2),
                            SalePrice = acc.SalePrice,
                            MinStockLevel = acc.MinStockLevel
                        };
                        await _accessoryManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "YedekParca" && item.ItemId.HasValue)
                {
                    PartReadDto? part = await _partManager.GetByIdAsync(item.ItemId.Value);
                    if (part != null)
                    {
                        decimal weightedAvg;
                        if (part.StockQuantity > 0)
                        {
                            int oldQty = Math.Max(0, part.StockQuantity - item.Quantity);
                            if (oldQty <= 0)
                            {
                                weightedAvg = tlUnitPrice;
                            }
                            else
                            {
                                weightedAvg = ((oldQty * part.PurchasePrice) + (item.Quantity * tlUnitPrice)) / part.StockQuantity;
                            }
                        }
                        else
                        {
                            weightedAvg = tlUnitPrice;
                        }

                        PartUpdateDto updateDto = new PartUpdateDto
                        {
                            Id = part.Id,
                            CategoryId = part.CategoryId,
                            Name = part.Name,
                            StockQuantity = part.StockQuantity,
                            PurchasePrice = Math.Round(weightedAvg, 2),
                            MinStockLevel = part.MinStockLevel
                        };
                        await _partManager.UpdateAsync(updateDto);
                    }
                }
                else if (item.ItemType == "Device" && item.ItemId.HasValue)
                {
                    Device? device = await _deviceRepository.GetByIdAsync(item.ItemId.Value);
                    if (device != null)
                    {
                        device.PurchasePrice = tlUnitPrice;
                        _deviceRepository.Update(device);
                    }
                }
            }

            purchase.TotalAmount = tlTotal;
            purchase.UpdatedDate = DateTime.UtcNow;
            _purchaseRepository.Update(purchase);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("USD Purchase {PurchaseId} paid with rate {Rate}. Total TL: {Total}", id, rate, tlTotal);
        }

        public async Task<decimal> GetPaidPurchaseTotalByDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<Purchase> purchases = await _purchaseRepository.GetAllAsync(p =>
                p.Status != DataStatus.Passive &&
                !p.IsCancelled &&
                p.IsPaid &&
                p.CreatedDate >= startDateUtc && p.CreatedDate < endDateUtc);
            return purchases.Sum(p => p.TotalAmount);
        }

        public async Task<decimal> GetPaidPurchaseTotalByDateAsync(DateTime dateUtc)
        {
            DateTime dayStart = dateUtc.Date;
            DateTime dayEnd = dayStart.AddDays(1);
            return await GetPaidPurchaseTotalByDateRangeAsync(dayStart, dayEnd);
        }

        public async Task<bool> HasUnpaidUsdPurchasesAsync()
        {
            return await _purchaseRepository.AnyAsync(p => p.Currency == "USD" && !p.IsPaid && !p.IsCancelled && p.Status != DataStatus.Passive);
        }

        public async Task<bool> HasUnpaidDeferredPurchasesAsync()
        {
            return await _purchaseRepository.AnyAsync(p => p.IsDeferred && !p.IsPaid && !p.IsCancelled && p.Status != DataStatus.Passive);
        }

        public async Task<bool> HasUnpaidDeferredPurchaseForItemAsync(string itemType, int itemId)
        {
            return await _purchaseRepository.HasUnpaidDeferredPurchaseForItemAsync(itemType, itemId);
        }

        public async Task<decimal?> GetLastPurchasePriceForItemAsync(string itemType, int itemId)
        {
            return await _purchaseRepository.GetLastPurchasePriceForItemAsync(itemType, itemId);
        }
    }
}
