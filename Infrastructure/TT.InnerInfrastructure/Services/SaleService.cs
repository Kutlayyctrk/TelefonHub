using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Accessory;
using TT.Application.DTOs.AccessoryCategory;
using TT.Application.DTOs.Customer;
using TT.Application.DTOs.Device;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.DTOs.DeviceModel;
using TT.Application.DTOs.Sale;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;

namespace TT.InnerInfrastructure.Services
{
    public class SaleService : ISaleService
    {
        private readonly IDeviceManager _deviceManager;
        private readonly IDeviceBrandManager _brandManager;
        private readonly IDeviceModelManager _modelManager;
        private readonly IAccessoryManager _accessoryManager;
        private readonly IAccessoryCategoryManager _categoryManager;
        private readonly ICustomerManager _customerManager;
        private readonly ISaleRepository _saleRepository;
        private readonly IDeviceRepository _deviceRepository;
        private readonly IMarketService _marketService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<SaleService> _logger;
        private readonly IAutoNotificationService _autoNotification;

        public SaleService(
            IDeviceManager deviceManager,
            IDeviceBrandManager brandManager,
            IDeviceModelManager modelManager,
            IAccessoryManager accessoryManager,
            IAccessoryCategoryManager categoryManager,
            ICustomerManager customerManager,
            ISaleRepository saleRepository,
            IDeviceRepository deviceRepository,
            IMarketService marketService,
            IUnitOfWork unitOfWork,
            ILogger<SaleService> logger,
            IAutoNotificationService autoNotification)
        {
            _deviceManager = deviceManager;
            _brandManager = brandManager;
            _modelManager = modelManager;
            _accessoryManager = accessoryManager;
            _categoryManager = categoryManager;
            _customerManager = customerManager;
            _saleRepository = saleRepository;
            _deviceRepository = deviceRepository;
            _marketService = marketService;
            _unitOfWork = unitOfWork;
            _logger = logger;
            _autoNotification = autoNotification;
        }

        public async Task<SaleCreateViewModel> GetCreateViewModelAsync()
        {
            IEnumerable<DeviceReadDto> devices = await _deviceManager.GetUnsoldAsync() ?? [];
            IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync() ?? [];
            IEnumerable<DeviceModelReadDto> models = await _modelManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryCategoryReadDto> categories = await _categoryManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync() ?? [];

            return new SaleCreateViewModel
            {
                Devices = devices,
                Brands = brands,
                Models = models,
                Categories = categories,
                Accessories = accessories
            };
        }

        public async Task<IEnumerable<CustomerReadDto>> SearchCustomersAsync(string query)
        {
            return await _customerManager.SearchAsync(query);
        }

        public async Task<SaleCartResult> ProcessCartSaleAsync(CartSaleRequestDto request)
        {
            SaleCartResult result = new SaleCartResult();

            if (request.Devices.Count == 0 && request.Accessories.Count == 0)
            {
                result.Errors.Add("Sepet boş.");
                return result;
            }

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                // Resolve or create customer
                int? resolvedCustomerId = request.CustomerId;
                string? resolvedName = request.CustomerName;
                string? resolvedPhone = request.CustomerPhone;

                if (request.CustomerId.HasValue && request.CustomerId.Value > 0)
                {
                    CustomerReadDto? existing = await _customerManager.GetByIdAsync(request.CustomerId.Value);
                    if (existing != null)
                    {
                        resolvedName = existing.FullName;
                        resolvedPhone = existing.PhoneNumber;
                    }
                }
                // Handle customer creation if needed
                if (!request.CustomerId.HasValue && !string.IsNullOrWhiteSpace(request.CustomerName) && !string.IsNullOrWhiteSpace(request.CustomerPhone))
                {
                    try
                    {
                        var customer = await _customerManager.GetOrCreateAsync(request.CustomerName.Trim(), request.CustomerPhone.Trim());
                        resolvedCustomerId = customer.Id;
                        resolvedName = customer.FullName;
                        resolvedPhone = customer.PhoneNumber;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "SalesService: Müşteri oluşturma sırasında hata oluştu.");
                    }
                }

                // KDV ve Komisyon baz fiyat üzerinden bağımsız hesaplanır
                decimal cartSubTotal = request.Devices.Sum(d => d.SalePrice) + request.Accessories.Sum(a => a.SalePrice * a.Quantity);
                decimal vatPct = request.VatPercent ?? 0;
                decimal commPct = request.CommissionPercent ?? 0;
                decimal totalVatAmount = cartSubTotal * vatPct / 100m;
                decimal totalCommAmount = cartSubTotal * commPct / 100m;
                decimal grandTotal = cartSubTotal;

                // Determine sale type
                bool hasDevices = request.Devices.Count > 0;
                bool hasAccessories = request.Accessories.Count > 0;
                string saleType = (hasDevices && hasAccessories) ? "Karma" : hasDevices ? "Cihaz" : "Aksesuar";

                // Create Sale entity
                Sale sale = new Sale
                {
                    CustomerId = resolvedCustomerId > 0 ? resolvedCustomerId : null,
                    CustomerName = resolvedName,
                    CustomerPhone = resolvedPhone,
                    SaleType = saleType,
                    PaymentType = request.PaymentType,
                    ItemCount = request.Devices.Count + request.Accessories.Count,
                    TotalQuantity = request.Devices.Count + request.Accessories.Sum(a => a.Quantity),
                    SubTotal = cartSubTotal,
                    VatPercent = request.VatPercent,
                    CommissionPercent = request.CommissionPercent,
                    VatAmount = totalVatAmount,
                    CommissionAmount = totalCommAmount,
                    GrandTotal = grandTotal
                };

                await _saleRepository.AddAsync(sale);

                // Process devices
                foreach (CartDeviceItemDto item in request.Devices)
                {
                    DeviceReadDto? device = await _deviceManager.GetByIdAsync(item.DeviceId);
                    if (device == null)
                    {
                        result.Errors.Add($"Cihaz bulunamadı (ID: {item.DeviceId}).");
                        continue;
                    }
                    if (device.IsSold)
                    {
                        result.Errors.Add($"{device.BrandName} {device.ModelName} zaten satılmış.");
                        continue;
                    }

                    decimal ratio = cartSubTotal > 0 ? item.SalePrice / cartSubTotal : 0;
                    decimal deviceVat = Math.Round(totalVatAmount * ratio, 2);
                    decimal deviceComm = Math.Round(totalCommAmount * ratio, 2);

                    DeviceUpdateDto updateDto = device.ToUpdateDto();
                    updateDto.SalePrice = item.SalePrice;
                    updateDto.IsSold = true;
                    updateDto.SoldDate = TTDateTime.Now;
                    updateDto.BuyerName = resolvedName;
                    updateDto.BuyerPhone = resolvedPhone;
                    updateDto.PaymentType = request.PaymentType;
                    updateDto.VatPercent = request.VatPercent;
                    updateDto.CommissionPercent = request.CommissionPercent;
                    updateDto.VatAmount = deviceVat;
                    updateDto.CommissionAmount = deviceComm;

                    await _deviceManager.UpdateAsync(updateDto);

                    // Markette aktif ilanı varsa "Satıldı" olarak işaretle
                    try { await _marketService.MarkListingAsSoldByDeviceIdAsync(item.DeviceId); }
                    catch (Exception ex) { _logger.LogWarning(ex, "Market ilanı satıldı olarak işaretlenemedi: DeviceId={DeviceId}", item.DeviceId); }

                    string deviceName = $"{device.BrandName} {device.ModelName}".Trim();
                    sale.SaleItems.Add(new SaleItem
                    {
                        ItemType = "Device",
                        ItemId = device.Id,
                        ItemName = deviceName,
                        Quantity = 1,
                        UnitPrice = item.SalePrice,
                        UnitCost = device.PurchasePrice + device.AdditionalCost,
                        TotalPrice = item.SalePrice,
                        IsSecondHand = device.IsSecondHand
                    });

                    if (request.IsYonetici)
                        result.Successes.Add($"{deviceName} satıldı. Kâr: ₺{(item.SalePrice - device.PurchasePrice):N2}");
                    else
                        result.Successes.Add($"{deviceName} satıldı.");
                }

                // Process accessories
                foreach (CartAccessoryItemDto item in request.Accessories)
                {
                    AccessoryReadDto? accessory = await _accessoryManager.GetByIdAsync(item.AccessoryId);
                    string accName = accessory?.Name ?? $"Aksesuar #{item.AccessoryId}";

                    decimal accLineTotal = item.SalePrice * item.Quantity;
                    decimal ratio = cartSubTotal > 0 ? accLineTotal / cartSubTotal : 0;
                    decimal accVat = Math.Round(totalVatAmount * ratio, 2);
                    decimal accComm = Math.Round(totalCommAmount * ratio, 2);

                    decimal effectivePricePerUnit = item.SalePrice;

                    AccessorySellDto sellDto = new AccessorySellDto
                    {
                        AccessoryId = item.AccessoryId,
                        Quantity = item.Quantity,
                        SalePrice = effectivePricePerUnit
                    };
                    await _accessoryManager.SellAsync(sellDto);

                    sale.SaleItems.Add(new SaleItem
                    {
                        ItemType = "Accessory",
                        ItemId = item.AccessoryId,
                        ItemName = accName,
                        Quantity = item.Quantity,
                        UnitPrice = item.SalePrice,
                        UnitCost = accessory?.PurchasePrice ?? 0,
                        TotalPrice = accLineTotal
                    });

                    string priceNote = item.IsGift ? " (Hediye - cihaz fiyatından düşüldü)" : "";
                    result.Successes.Add($"{item.Quantity} adet {accName} satıldı.{priceNote}");
                }

                if (result.Errors.Count == 0)
                {
                    await _unitOfWork.CommitAsync();

                    // Assign staff to sale (sale.Id is available after CommitAsync)
                    if (request.StaffId.HasValue && request.StaffId.Value > 0 && sale.Id > 0)
                    {
                        await _saleRepository.AssignStaffToSaleAsync(sale.Id, request.StaffId.Value);
                        await _unitOfWork.CommitAsync();
                    }

                    await _unitOfWork.CommitTransactionAsync();
                    result.SaleId = sale.Id;

                    // Auto-notification: Minimum stok seviyesi kontrolü (satış sonrası)
                    try
                    {
                        foreach (CartAccessoryItemDto item in request.Accessories)
                        {
                            AccessoryReadDto? acc = await _accessoryManager.GetByIdAsync(item.AccessoryId);
                            if (acc != null && acc.MinStockLevel > 0 && acc.StockQuantity < acc.MinStockLevel)
                            {
                                await _autoNotification.SendToRoleAsync(sale.TenantId, TenantRole.Yonetici | TenantRole.Kasiyer,
                                    "Minimum Stok Uyar\u0131s\u0131",
                                    $"{acc.Name} sto\u011fu kritik seviyede! Mevcut: {acc.StockQuantity}, Minimum: {acc.MinStockLevel}",
                                    NotificationType.Warning,
                                    "/Accessory");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error checking minimum stock after sale");
                    }
                }
                else
                {
                    await _unitOfWork.RollbackTransactionAsync();
                }
            }
            catch (Exception)
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            return result;
        }

        public async Task<List<SalesHistoryItemDto>> GetSalesHistoryAsync(DateTime startDate, DateTime endDate)
        {
            IEnumerable<Sale> salesEnum = await _saleRepository.GetSalesInDateRangeAsync(startDate, endDate) ?? [];
            List<Sale> sales = salesEnum.ToList();

            List<SalesHistoryItemDto> result = [];

            foreach (Sale sale in sales)
            {
                SaleItem? firstItem = sale.SaleItems.FirstOrDefault();
                string displayName;
                string? imei = null;
                Device? resolvedDevice = null;

                if (sale.SaleItems.Count == 1 && firstItem != null)
                {
                    displayName = firstItem.ItemName;
                    if (firstItem.ItemType == "Device")
                    {
                        resolvedDevice = await _deviceRepository.GetByIdAsync(firstItem.ItemId);
                        imei = resolvedDevice?.IMEI;
                    }
                }
                else
                {
                    displayName = string.Join(", ", sale.SaleItems.Select(si => si.ItemName));
                    if (displayName.Length > 80)
                        displayName = displayName[..77] + "...";
                }

                string type;
                if (sale.SaleType == "Karma")
                {
                    type = "Karma";
                }
                else if (sale.SaleType == "Aksesuar")
                {
                    type = "Aksesuar";
                }
                else
                {
                    // Cihaz satışı — SaleItem.IsSecondHand > resolvedDevice > DB lookup sırasıyla kontrol et
                    SaleItem? deviceItem = sale.SaleItems.FirstOrDefault(si => si.ItemType == "Device");
                    if (deviceItem?.IsSecondHand.HasValue == true)
                    {
                        // Yeni kayıt: satış anında kaydedilmiş IsSecondHand değerini kullan
                        type = deviceItem.IsSecondHand.Value ? "2. El" : "Sıfır";
                    }
                    else if (resolvedDevice != null)
                    {
                        // Eski kayıt, tek item'lı satış: Device tablosundan oku (device zaten yüklendi)
                        type = resolvedDevice.IsSecondHand ? "2. El" : "Sıfır";
                    }
                    else if (deviceItem != null)
                    {
                        // Eski kayıt: Device tablosundan lookup yap
                        Device? device = await _deviceRepository.GetByIdAsync(deviceItem.ItemId);
                        if (device != null)
                        {
                            type = device.IsSecondHand ? "2. El" : "Sıfır";
                        }
                        else
                        {
                            // Cihaz bulunamadı (silinmiş/passive) — varsayılan olarak 2. El kabul et
                            type = "2. El";
                        }
                    }
                    else
                    {
                        type = "Cihaz";
                    }
                }

                result.Add(new SalesHistoryItemDto
                {
                    Id = sale.Id,
                    SoldDate = sale.CreatedDate,
                    BrandName = displayName,
                    ModelName = "",
                    IMEI = imei,
                    Type = type,
                    SalePrice = sale.GrandTotal,
                    TotalCost = sale.SaleItems.Sum(x => x.UnitCost * x.Quantity),
                    VatAmount = sale.VatAmount,
                    CommissionAmount = sale.CommissionAmount,
                    TotalProfit = sale.GrandTotal - sale.VatAmount - sale.CommissionAmount - sale.SaleItems.Sum(x => x.UnitCost * x.Quantity),
                    BuyerName = sale.CustomerName,
                    BuyerPhone = sale.CustomerPhone,
                    IsAccessory = sale.SaleType == "Aksesuar",
                    Quantity = sale.TotalQuantity,
                    SaleId = sale.Id,
                    ItemCount = sale.ItemCount,
                    TotalQuantity = sale.TotalQuantity,
                    PaymentType = sale.PaymentType,
                    IsCancelled = sale.IsCancelled,
                    IsCancellationPending = sale.IsCancellationPending,
                    CancellationReason = sale.CancellationReason
                });
            }

            // Also include legacy device sales that don't have a Sale record
            DateTime? oldestSale = sales.Any() ? sales.Min(s => s.CreatedDate) : null;
            IEnumerable<DeviceReadDto> soldDevices = await _deviceManager.GetSoldInDateRangeAsync(startDate, endDate) ?? [];
            HashSet<int> deviceIdsInSales = sales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device").Select(si => si.ItemId))
                .ToHashSet();

            foreach (DeviceReadDto d in soldDevices.Where(d => !deviceIdsInSales.Contains(d.Id)))
            {
                result.Add(new SalesHistoryItemDto
                {
                    Id = d.Id,
                    SoldDate = d.SoldDate!.Value,
                    BrandName = d.BrandName ?? "-",
                    ModelName = d.ModelName ?? "",
                    IMEI = d.IMEI,
                    Type = d.IsSecondHand ? "2. El" : "Sıfır",
                    SalePrice = d.SalePrice,
                    TotalCost = d.PurchasePrice + d.AdditionalCost,
                    VatAmount = d.VatAmount,
                    CommissionAmount = d.CommissionAmount,
                    TotalProfit = d.SalePrice - d.PurchasePrice - d.AdditionalCost - d.VatAmount - d.CommissionAmount,
                    BuyerName = d.BuyerName,
                    BuyerPhone = d.BuyerPhone,
                    IsAccessory = false,
                    Quantity = 1,
                    PaymentType = d.PaymentType
                });
            }

            // Also include legacy accessory sales that don't have a Sale record
            IEnumerable<AccessoryReadDto> soldAccessories = await _accessoryManager.GetSoldInDateRangeAsync(startDate, endDate) ?? [];
            HashSet<int> accIdsInSales = sales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory").Select(si => si.ItemId))
                .ToHashSet();

            foreach (AccessoryReadDto a in soldAccessories.Where(a => !accIdsInSales.Contains(a.Id)))
            {
                result.Add(new SalesHistoryItemDto
                {
                    Id = a.Id,
                    SoldDate = a.LastSoldDate ?? a.CreatedDate,
                    BrandName = a.CategoryName ?? "-",
                    ModelName = a.Name ?? "",
                    IMEI = null,
                    Type = "Aksesuar",
                    SalePrice = a.TotalSoldRevenue,
                    TotalCost = a.TotalSoldRevenue - (a.TotalSoldProfit ?? 0),
                    VatAmount = 0,
                    CommissionAmount = 0,
                    TotalProfit = a.TotalSoldProfit ?? 0,
                    BuyerName = null,
                    BuyerPhone = null,
                    IsAccessory = true,
                    Quantity = a.TotalSoldQuantity
                });
            }

            return result.OrderByDescending(x => x.SoldDate).ToList();
        }

        public async Task<List<SalesHistoryItemDto>> SearchSalesHistoryAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return [];

            string q = query.Trim().ToLower();
            List<SalesHistoryItemDto> result = [];

            // 1) Satışlar: müşteri adı veya ürün adı ile eşleşenler
            IEnumerable<Sale> salesEnum = await _saleRepository.SearchSalesAsync(q);
            List<Sale> sales = salesEnum.ToList();
            HashSet<int> matchedSaleIds = sales.Select(s => s.Id).ToHashSet();

            foreach (Sale sale in sales)
            {
                SaleItem? firstItem = sale.SaleItems.FirstOrDefault();
                string displayName;
                string? imei = null;
                Device? resolvedDevice = null;

                if (sale.SaleItems.Count == 1 && firstItem != null)
                {
                    displayName = firstItem.ItemName;
                    if (firstItem.ItemType == "Device")
                    {
                        resolvedDevice = await _deviceRepository.GetByIdAsync(firstItem.ItemId);
                        imei = resolvedDevice?.IMEI;
                    }
                }
                else
                {
                    displayName = string.Join(", ", sale.SaleItems.Select(si => si.ItemName));
                    if (displayName.Length > 80)
                        displayName = displayName[..77] + "...";
                }

                string type;
                if (sale.SaleType == "Karma") type = "Karma";
                else if (sale.SaleType == "Aksesuar") type = "Aksesuar";
                else
                {
                    SaleItem? deviceItem = sale.SaleItems.FirstOrDefault(si => si.ItemType == "Device");
                    if (deviceItem?.IsSecondHand.HasValue == true)
                        type = deviceItem.IsSecondHand.Value ? "2. El" : "Sıfır";
                    else if (resolvedDevice != null)
                        type = resolvedDevice.IsSecondHand ? "2. El" : "Sıfır";
                    else if (deviceItem != null)
                    {
                        Device? dev = await _deviceRepository.GetByIdAsync(deviceItem.ItemId);
                        type = dev != null ? (dev.IsSecondHand ? "2. El" : "Sıfır") : "2. El";
                    }
                    else type = "Cihaz";
                }

                result.Add(new SalesHistoryItemDto
                {
                    Id = sale.Id,
                    SoldDate = sale.CreatedDate,
                    BrandName = displayName,
                    ModelName = "",
                    IMEI = imei,
                    Type = type,
                    SalePrice = sale.GrandTotal,
                    TotalCost = sale.SaleItems.Sum(x => x.UnitCost * x.Quantity),
                    VatAmount = sale.VatAmount,
                    CommissionAmount = sale.CommissionAmount,
                    TotalProfit = sale.GrandTotal - sale.VatAmount - sale.CommissionAmount - sale.SaleItems.Sum(x => x.UnitCost * x.Quantity),
                    BuyerName = sale.CustomerName,
                    BuyerPhone = sale.CustomerPhone,
                    IsAccessory = sale.SaleType == "Aksesuar",
                    Quantity = sale.TotalQuantity,
                    SaleId = sale.Id,
                    ItemCount = sale.ItemCount,
                    TotalQuantity = sale.TotalQuantity,
                    PaymentType = sale.PaymentType,
                    IsCancelled = sale.IsCancelled,
                    IsCancellationPending = sale.IsCancellationPending,
                    CancellationReason = sale.CancellationReason
                });
            }

            // 2) IMEI araması: Satış kaydı olmayan eski cihazlar + IMEI ile eşleşen cihazlar
            HashSet<int> deviceIdsInSales = sales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Device").Select(si => si.ItemId))
                .ToHashSet();

            IEnumerable<Device> imeiDevices = await _deviceRepository.GetFilteredAsync(d =>
                d.IsSold == true &&
                d.IMEI != null && d.IMEI.ToLower().Contains(q));

            foreach (Device d in imeiDevices.Where(d => !deviceIdsInSales.Contains(d.Id)))
            {
                result.Add(new SalesHistoryItemDto
                {
                    Id = d.Id,
                    SoldDate = d.SoldDate!.Value,
                    BrandName = (d.Brand?.Name ?? "-"),
                    ModelName = d.Model?.Name ?? "",
                    IMEI = d.IMEI,
                    Type = d.IsSecondHand ? "2. El" : "Sıfır",
                    SalePrice = d.SalePrice,
                    TotalCost = d.PurchasePrice + d.AdditionalCost,
                    VatAmount = d.VatAmount,
                    CommissionAmount = d.CommissionAmount,
                    TotalProfit = d.SalePrice - d.PurchasePrice - d.AdditionalCost - d.VatAmount - d.CommissionAmount,
                    BuyerName = d.BuyerName,
                    BuyerPhone = d.BuyerPhone,
                    IsAccessory = false,
                    Quantity = 1,
                    PaymentType = d.PaymentType
                });
            }

            // 3) Aksesuar araması: ad veya barkod ile eşleşenler
            IEnumerable<AccessoryReadDto> allAccessories = await _accessoryManager.GetAllAsync() ?? [];
            HashSet<int> accIdsInSales = sales
                .SelectMany(s => s.SaleItems.Where(si => si.ItemType == "Accessory").Select(si => si.ItemId))
                .ToHashSet();

            foreach (AccessoryReadDto a in allAccessories.Where(a =>
                a.TotalSoldQuantity > 0 &&
                !accIdsInSales.Contains(a.Id) &&
                ((a.Name ?? "").ToLower().Contains(q) ||
                 (a.BarcodeNumber ?? "").ToLower().Contains(q) ||
                 (a.CategoryName ?? "").ToLower().Contains(q))))
            {
                result.Add(new SalesHistoryItemDto
                {
                    Id = a.Id,
                    SoldDate = a.LastSoldDate ?? a.CreatedDate,
                    BrandName = a.CategoryName ?? "-",
                    ModelName = a.Name ?? "",
                    IMEI = null,
                    Type = "Aksesuar",
                    SalePrice = a.TotalSoldRevenue,
                    TotalCost = a.TotalSoldRevenue - (a.TotalSoldProfit ?? 0),
                    VatAmount = 0,
                    CommissionAmount = 0,
                    TotalProfit = a.TotalSoldProfit ?? 0,
                    BuyerName = null,
                    IsAccessory = true,
                    Quantity = a.TotalSoldQuantity
                });
            }

            return result.OrderByDescending(x => x.SoldDate).ToList();
        }

        public async Task<List<SalesHistoryItemDto>> GetCancelledSalesHistoryAsync(DateTime startDate, DateTime endDate)
        {
            IEnumerable<Sale> salesEnum = await _saleRepository.GetCancelledSalesInDateRangeAsync(startDate, endDate) ?? [];
            List<Sale> sales = salesEnum.ToList();
            List<SalesHistoryItemDto> result = [];

            foreach (Sale sale in sales)
            {
                SaleItem? firstItem = sale.SaleItems.FirstOrDefault();
                string displayName = sale.SaleItems.Count == 1 && firstItem != null
                    ? firstItem.ItemName
                    : string.Join(", ", sale.SaleItems.Select(si => si.ItemName));

                if (displayName.Length > 80)
                    displayName = displayName[..77] + "...";

                string type = sale.SaleType switch
                {
                    "Karma" => "Karma",
                    "Aksesuar" => "Aksesuar",
                    _ => "Cihaz"
                };

                result.Add(new SalesHistoryItemDto
                {
                    Id = sale.Id,
                    SoldDate = sale.CreatedDate,
                    BrandName = displayName,
                    ModelName = "",
                    IMEI = null,
                    Type = type,
                    SalePrice = sale.GrandTotal,
                    TotalCost = sale.SaleItems.Sum(x => x.UnitCost * x.Quantity),
                    VatAmount = sale.VatAmount,
                    CommissionAmount = sale.CommissionAmount,
                    TotalProfit = 0,
                    BuyerName = sale.CustomerName,
                    BuyerPhone = sale.CustomerPhone,
                    IsAccessory = sale.SaleType == "Aksesuar",
                    Quantity = sale.TotalQuantity,
                    SaleId = sale.Id,
                    ItemCount = sale.ItemCount,
                    TotalQuantity = sale.TotalQuantity,
                    IsCancelled = true,
                    CancellationReason = sale.CancellationReason
                });
            }

            return result;
        }

        public async Task<SaleDetailViewModel?> GetSaleDetailAsync(int saleId)
        {
            Sale? sale = await _saleRepository.GetByIdIncludingCancelledAsync(saleId);

            if (sale == null) return null;

            var assignedStaff = await _saleRepository.GetAssignedStaffAsync(saleId);

            return new SaleDetailViewModel
            {
                SaleId = sale.Id,
                SaleDate = sale.CreatedDate,
                SaleType = sale.SaleType,
                PaymentType = sale.PaymentType,
                CustomerName = sale.CustomerName,
                CustomerPhone = sale.CustomerPhone,
                ItemCount = sale.ItemCount,
                TotalQuantity = sale.TotalQuantity,
                SubTotal = sale.SubTotal,
                VatPercent = sale.VatPercent,
                CommissionPercent = sale.CommissionPercent,
                VatAmount = sale.VatAmount,
                CommissionAmount = sale.CommissionAmount,
                GrandTotal = sale.GrandTotal,
                AssignedStaffName = assignedStaff?.StaffName,
                IsCancelled = sale.IsCancelled,
                IsCancellationPending = sale.IsCancellationPending,
                CancellationReason = sale.CancellationReason,
                Items = await MapSaleItemsAsync(sale.SaleItems)
            };
        }

        private async Task<List<SaleDetailItemDto>> MapSaleItemsAsync(IEnumerable<SaleItem> saleItems)
        {
            var itemList = saleItems.ToList();
            var deviceIds = itemList
                .Where(si => si.ItemType == "Device")
                .Select(si => si.ItemId)
                .Distinct()
                .ToList();

            Dictionary<int, (string? Imei, string? Color)> deviceMap = [];
            if (deviceIds.Count > 0)
            {
                var devices = await _deviceRepository.GetFilteredAsync(d => deviceIds.Contains(d.Id));
                deviceMap = devices.ToDictionary(d => d.Id, d => (d.IMEI, d.Color));
            }

            return itemList.Select(si =>
            {
                deviceMap.TryGetValue(si.ItemId, out var deviceInfo);
                return new SaleDetailItemDto
                {
                    SaleItemId = si.Id,
                    ItemType = si.ItemType,
                    ItemId = si.ItemId,
                    ItemName = si.ItemName,
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    UnitCost = si.UnitCost,
                    TotalPrice = si.TotalPrice,
                    IsSecondHand = si.IsSecondHand,
                    Imei = si.ItemType == "Device" ? deviceInfo.Imei : null,
                    Color = si.ItemType == "Device" ? deviceInfo.Color : null
                };
            }).ToList();
        }

        public async Task<DeviceReadDto?> GetDeviceSaleDetailAsync(int id)
        {
            return await _deviceManager.GetByIdAsync(id);
        }

        public async Task UndoDeviceSaleAsync(int deviceId)
        {
            DeviceReadDto? device = await _deviceManager.GetByIdAsync(deviceId)
                ?? throw new KeyNotFoundException($"Cihaz bulunamadı (ID: {deviceId}).");

            if (!device.IsSold)
                throw new InvalidOperationException("Bu cihaz zaten satılmamış.");

            DeviceUpdateDto updateDto = device.ToUpdateDto();
            updateDto.IsSold = false;
            updateDto.SoldDate = null;
            updateDto.BuyerName = null;
            updateDto.BuyerPhone = null;

            await _deviceManager.UpdateAsync(updateDto);
            _logger.LogInformation("Device sale undone: DeviceId={DeviceId}", deviceId);
        }

        public async Task UndoSaleAsync(int saleId, string cancellationReason)
        {
            Sale? sale = await _saleRepository.GetByIdWithItemsAsync(saleId);

            if (sale == null)
                throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                List<string> errors = [];

                foreach (SaleItem item in sale.SaleItems)
                {
                    if (item.ItemType == "Device")
                    {
                        try
                        {
                            await UndoDeviceSaleAsync(item.ItemId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Satış iptali sırasında cihaz geri alınamadı: DeviceId={DeviceId}, SaleId={SaleId}", item.ItemId, saleId);
                            errors.Add($"Cihaz #{item.ItemId} geri alınamadı: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "Accessory")
                    {
                        try
                        {
                            await _accessoryManager.UndoSaleAsync(item.ItemId, item.Quantity, item.UnitPrice);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Satış iptali sırasında aksesuar stok iadesi yapılamadı: AccessoryId={AccessoryId}, SaleId={SaleId}", item.ItemId, saleId);
                            errors.Add($"Aksesuar #{item.ItemId} stok iadesi yapılamadı: {ex.Message}");
                        }
                    }
                }

                if (errors.Count > 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw new InvalidOperationException($"Satış iptali sırasında hatalar oluştu: {string.Join("; ", errors)}");
                }

                sale.IsCancelled = true;
                sale.IsCancellationPending = false;
                sale.CancelledAt = TTDateTime.Now;
                sale.CancellationReason = cancellationReason;
                _saleRepository.Update(sale);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation("Sale undone: SaleId={SaleId}, Reason={Reason}", saleId, cancellationReason);
            }
            catch (InvalidOperationException)
            {
                // Already rolled back above for business errors
                throw;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task RequestCancellationAsync(int saleId, string reason)
        {
            var sale = await _saleRepository.GetByIdAsync(saleId)
                ?? throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");

            if (sale.IsCancelled)
                 throw new InvalidOperationException("Bu satış zaten iptal edilmiş.");

            sale.IsCancellationPending = true;
            sale.CancellationReason = reason;

            _saleRepository.Update(sale);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("Cancellation requested: SaleId={SaleId}, Reason={Reason}", saleId, reason);

            // Auto-notification: Yönetici'ye iptal talebi bildirimi
            if (sale.TenantId > 0)
            {
                await _autoNotification.SendToRoleAsync(sale.TenantId, TenantRole.Yonetici,
                    "Sat\u0131\u015f \u0130ptali Onay\u0131 Bekliyor",
                    $"Sat\u0131\u015f #{saleId} i\u00e7in iptal talebi olu\u015fturuldu. Onay\u0131n\u0131z bekleniyor.",
                    NotificationType.Warning,
                    $"/Sales/SaleDetail/{saleId}");
            }
        }

        public async Task ApproveCancellationAsync(int saleId)
        {
            var sale = await _saleRepository.GetByIdAsync(saleId)
                ?? throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");

            if (!sale.IsCancellationPending)
                 throw new InvalidOperationException("Bu satış için iptal talebi bulunmuyor.");

            string reason = sale.CancellationReason ?? "Yönetici onayıyla iptal edildi.";
            
            await UndoSaleAsync(saleId, reason);

            // Auto-notification: Kasiyer ve SatisPersoneli'ne onay bildirimi
            if (sale.TenantId > 0)
            {
                await _autoNotification.SendToRoleAsync(sale.TenantId, TenantRole.Kasiyer | TenantRole.SatisPersoneli,
                    "Sat\u0131\u015f \u0130ptali Onayland\u0131",
                    $"Sat\u0131\u015f #{saleId} iptal talebi onayland\u0131.",
                    NotificationType.Success,
                    $"/Sales/SaleDetail/{saleId}");
            }
        }

        public async Task RejectCancellationAsync(int saleId)
        {
            var sale = await _saleRepository.GetByIdAsync(saleId)
                ?? throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");

            if (!sale.IsCancellationPending)
                 throw new InvalidOperationException("Bu satış için bekleyen bir iptal talebi bulunmuyor.");

            sale.IsCancellationPending = false;
            sale.CancellationReason = null;

            _saleRepository.Update(sale);
            await _unitOfWork.CommitAsync();
            _logger.LogInformation("Cancellation rejected: SaleId={SaleId}", saleId);

            // Auto-notification: Kasiyer ve SatisPersoneli'ne red bildirimi
            if (sale.TenantId > 0)
            {
                await _autoNotification.SendToRoleAsync(sale.TenantId, TenantRole.Kasiyer | TenantRole.SatisPersoneli,
                    "Sat\u0131\u015f \u0130ptali Reddedildi",
                    $"Sat\u0131\u015f #{saleId} iptal talebi reddedildi.",
                    NotificationType.Warning,
                    $"/Sales/SaleDetail/{saleId}");
            }
        }

        public async Task RevertSaleCancellationAsync(int saleId)
        {
            Sale? sale = await _saleRepository.GetByIdIncludingCancelledAsync(saleId);
            if (sale == null) throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");
            if (!sale.IsCancelled) throw new InvalidOperationException("Bu satış iptal edilmemiş.");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                List<string> errors = [];

                foreach (SaleItem item in sale.SaleItems)
                {
                    if (item.ItemType == "Device")
                    {
                        try
                        {
                            DeviceReadDto? device = await _deviceManager.GetByIdAsync(item.ItemId);
                            if (device == null)
                                throw new InvalidOperationException($"Cihaz #{item.ItemId} bulunamadı.");
                            if (device.IsSold)
                                throw new InvalidOperationException($"Cihaz #{item.ItemId} zaten başka bir satışta satılmış.");

                            DeviceUpdateDto updateDto = device.ToUpdateDto();
                            updateDto.IsSold = true;
                            updateDto.SoldDate = sale.CreatedDate;
                            updateDto.BuyerName = sale.CustomerName;
                            updateDto.BuyerPhone = sale.CustomerPhone;
                            await _deviceManager.UpdateAsync(updateDto);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Satış iptali geri çekme sırasında cihaz tekrar satılamadı: DeviceId={DeviceId}, SaleId={SaleId}", item.ItemId, saleId);
                            errors.Add($"Cihaz #{item.ItemId}: {ex.Message}");
                        }
                    }
                    else if (item.ItemType == "Accessory")
                    {
                        try
                        {
                            AccessorySellDto sellDto = new AccessorySellDto
                            {
                                AccessoryId = item.ItemId,
                                Quantity = item.Quantity,
                                SalePrice = item.UnitPrice
                            };
                            await _accessoryManager.SellAsync(sellDto);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Satış iptali geri çekme sırasında aksesuar stok düşülemedi: AccessoryId={AccessoryId}, SaleId={SaleId}", item.ItemId, saleId);
                            errors.Add($"Aksesuar #{item.ItemId}: {ex.Message}");
                        }
                    }
                }

                if (errors.Count > 0)
                {
                    await _unitOfWork.RollbackTransactionAsync();
                    throw new InvalidOperationException($"Satış iptali geri çekme sırasında hatalar oluştu: {string.Join("; ", errors)}");
                }

                sale.IsCancelled = false;
                sale.CancelledAt = null;
                sale.CancellationReason = null;
                sale.IsCancellationPending = false;
                _saleRepository.Update(sale);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation("Sale cancellation reverted: SaleId={SaleId}", saleId);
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

        public async Task UpdateDeviceSaleAsync(int deviceId, decimal salePrice, string? buyerName, string? buyerPhone,
            string? imei = null, string? condition = null, string? storage = null,
            int? batteryPercentage = null, bool? hasBox = null, bool? hasInvoice = null)
        {
            DeviceReadDto? device = await _deviceManager.GetByIdAsync(deviceId)
                ?? throw new KeyNotFoundException($"Cihaz bulunamadı (ID: {deviceId}).");

            if (!device.IsSold)
                throw new InvalidOperationException("Bu cihaz satılmamış, düzenleme yapılamaz.");

            DeviceUpdateDto updateDto = device.ToUpdateDto();
            updateDto.IMEI = imei ?? device.IMEI;
            updateDto.Condition = condition ?? device.Condition;
            updateDto.SalePrice = salePrice;
            updateDto.IsSold = true;
            updateDto.BuyerName = buyerName;
            updateDto.BuyerPhone = buyerPhone;
            updateDto.HasInvoice = hasInvoice ?? device.HasInvoice;
            updateDto.Storage = storage ?? device.Storage;
            updateDto.BatteryPercentage = batteryPercentage ?? device.BatteryPercentage;
            updateDto.HasBox = hasBox ?? device.HasBox;

            await _deviceManager.UpdateAsync(updateDto);
            _logger.LogInformation("Device sale updated: DeviceId={DeviceId} NewPrice={Price}", deviceId, salePrice);
        }

        public async Task UpdateSaleAsync(SaleEditDto dto)
        {
            Sale? sale = await _saleRepository.GetByIdWithItemsAsync(dto.SaleId)
                ?? throw new KeyNotFoundException($"Satış bulunamadı (ID: {dto.SaleId}).");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                // 1. Remove items
                foreach (int removedId in dto.RemovedSaleItemIds)
                {
                    SaleItem? itemToRemove = sale.SaleItems.FirstOrDefault(si => si.Id == removedId);
                    if (itemToRemove == null) continue;

                    if (itemToRemove.ItemType == "Device")
                    {
                        // Return device to stock
                        DeviceReadDto? device = await _deviceManager.GetByIdAsync(itemToRemove.ItemId);
                        if (device != null && device.IsSold)
                        {
                            DeviceUpdateDto undoDto = device.ToUpdateDto();
                            undoDto.IsSold = false;
                            undoDto.SoldDate = null;
                            undoDto.BuyerName = null;
                            undoDto.BuyerPhone = null;
                            await _deviceManager.UpdateAsync(undoDto);
                        }
                    }
                    else if (itemToRemove.ItemType == "Accessory")
                    {
                        // Return accessory stock
                        await _accessoryManager.UndoSaleAsync(itemToRemove.ItemId, itemToRemove.Quantity, itemToRemove.UnitPrice);
                    }

                    sale.SaleItems.Remove(itemToRemove);
                    _saleRepository.RemoveSaleItem(itemToRemove);
                }

                // 2. Update existing items
                foreach (SaleEditItemDto editItem in dto.Items)
                {
                    SaleItem? saleItem = sale.SaleItems.FirstOrDefault(si => si.Id == editItem.SaleItemId);
                    if (saleItem == null) continue;

                    int oldQty = saleItem.Quantity;
                    int qtyDiff = editItem.Quantity - oldQty;

                    // Adjust accessory stock if quantity changed
                    if (saleItem.ItemType == "Accessory" && qtyDiff != 0)
                    {
                        if (qtyDiff > 0)
                        {
                            AccessorySellDto sellDto = new AccessorySellDto
                            {
                                AccessoryId = saleItem.ItemId,
                                Quantity = qtyDiff,
                                SalePrice = editItem.UnitPrice
                            };
                            await _accessoryManager.SellAsync(sellDto);
                        }
                        else
                        {
                            await _accessoryManager.UndoSaleAsync(saleItem.ItemId, Math.Abs(qtyDiff), saleItem.UnitPrice);
                        }
                    }

                    saleItem.Quantity = editItem.Quantity;
                    saleItem.UnitPrice = editItem.UnitPrice;
                    saleItem.TotalPrice = editItem.Quantity * editItem.UnitPrice;
                }

                // 3. Add new devices
                foreach (SaleEditNewDeviceDto newDev in dto.NewDevices)
                {
                    DeviceReadDto? device = await _deviceManager.GetByIdAsync(newDev.DeviceId);
                    if (device == null)
                        throw new InvalidOperationException($"Cihaz bulunamadı (ID: {newDev.DeviceId}).");
                    if (device.IsSold)
                        throw new InvalidOperationException($"{device.BrandName} {device.ModelName} zaten satılmış.");

                    DeviceUpdateDto updateDto = device.ToUpdateDto();
                    updateDto.SalePrice = newDev.SalePrice;
                    updateDto.IsSold = true;
                    updateDto.SoldDate = sale.CreatedDate; // Use original sale date
                    updateDto.BuyerName = sale.CustomerName;
                    updateDto.BuyerPhone = sale.CustomerPhone;
                    updateDto.PaymentType = dto.PaymentType;
                    await _deviceManager.UpdateAsync(updateDto);

                    string deviceName = $"{device.BrandName} {device.ModelName}".Trim();
                    sale.SaleItems.Add(new SaleItem
                    {
                        ItemType = "Device",
                        ItemId = device.Id,
                        ItemName = deviceName,
                        Quantity = 1,
                        UnitPrice = newDev.SalePrice,
                        UnitCost = device.PurchasePrice,
                        TotalPrice = newDev.SalePrice,
                        IsSecondHand = device.IsSecondHand
                    });
                }

                // 4. Add new accessories
                foreach (SaleEditNewAccessoryDto newAcc in dto.NewAccessories)
                {
                    AccessoryReadDto? accessory = await _accessoryManager.GetByIdAsync(newAcc.AccessoryId);
                    if (accessory == null)
                        throw new InvalidOperationException($"Aksesuar bulunamadı (ID: {newAcc.AccessoryId}).");

                    AccessorySellDto sellDto = new AccessorySellDto
                    {
                        AccessoryId = newAcc.AccessoryId,
                        Quantity = newAcc.Quantity,
                        SalePrice = newAcc.SalePrice
                    };
                    await _accessoryManager.SellAsync(sellDto);

                    sale.SaleItems.Add(new SaleItem
                    {
                        ItemType = "Accessory",
                        ItemId = newAcc.AccessoryId,
                        ItemName = accessory.Name,
                        Quantity = newAcc.Quantity,
                        UnitPrice = newAcc.SalePrice,
                        UnitCost = accessory.PurchasePrice,
                        TotalPrice = newAcc.Quantity * newAcc.SalePrice
                    });
                }

                // 5. Recalculate sale totals
                bool hasDevices = sale.SaleItems.Any(si => si.ItemType == "Device");
                bool hasAccessories = sale.SaleItems.Any(si => si.ItemType == "Accessory");
                sale.SaleType = (hasDevices && hasAccessories) ? "Karma" : hasDevices ? "Cihaz" : "Aksesuar";

                sale.PaymentType = dto.PaymentType;
                sale.ItemCount = sale.SaleItems.Count;
                sale.TotalQuantity = sale.SaleItems.Sum(si => si.Quantity);
                sale.SubTotal = sale.SaleItems.Sum(si => si.TotalPrice);

                if (dto.PaymentType == "Kart")
                {
                    sale.VatPercent = dto.VatPercent ?? 0;
                    sale.CommissionPercent = dto.CommissionPercent ?? 0;
                    sale.VatAmount = sale.SubTotal * (sale.VatPercent ?? 0) / 100m;
                    sale.CommissionAmount = sale.SubTotal * (sale.CommissionPercent ?? 0) / 100m;
                }
                else
                {
                    sale.VatPercent = null;
                    sale.CommissionPercent = null;
                    sale.VatAmount = 0;
                    sale.CommissionAmount = 0;
                }

                // GrandTotal = SubTotal (KDV & Komisyon are internal deductions, not additions)
                sale.GrandTotal = sale.SubTotal;

                if (sale.SaleItems.Count == 0)
                    throw new InvalidOperationException("Satışta en az bir kalem bulunmalıdır.");

                _saleRepository.Update(sale);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
                _logger.LogInformation("Sale updated: SaleId={SaleId} NewTotal={Total} Items={ItemCount}", dto.SaleId, sale.GrandTotal, sale.ItemCount);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public async Task<SaleEditCartViewModel> GetEditCartViewModelAsync(int saleId)
        {
            SaleDetailViewModel? sale = await GetSaleDetailAsync(saleId);
            if (sale == null)
                throw new KeyNotFoundException($"Satış bulunamadı (ID: {saleId}).");

            IEnumerable<DeviceReadDto> devices = await _deviceManager.GetUnsoldAsync() ?? [];
            IEnumerable<DeviceBrandReadDto> brands = await _brandManager.GetAllAsync() ?? [];
            IEnumerable<DeviceModelReadDto> models = await _modelManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryCategoryReadDto> categories = await _categoryManager.GetAllAsync() ?? [];
            IEnumerable<AccessoryReadDto> accessories = await _accessoryManager.GetAllAsync() ?? [];

            return new SaleEditCartViewModel
            {
                Sale = sale,
                AvailableDevices = devices,
                Brands = brands,
                Models = models,
                Categories = categories,
                AvailableAccessories = accessories
            };
        }
    }
}
