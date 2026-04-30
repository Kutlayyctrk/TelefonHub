using TT.Domain.Utilities;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Repair;
using TT.Application.DTOs.Tenant;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;
using TT.Domain.Enums;

namespace TT.InnerInfrastructure.Managers
{
    public class RepairManager : BaseManager<Repair, RepairCreateDto, RepairUpdateDto, RepairDeleteDto, RepairReadDto>, IRepairManager
    {
        private readonly IRepairItemRepository _repairItemRepository;
        private readonly IPartRepository _partRepository;
        private readonly IDevicePasswordEncryptor _passwordEncryptor;
        private readonly IFeatureAccessService _featureAccess;
        private readonly IRepairRepository _repairRepository;
        private readonly IAutoNotificationService _autoNotification;
        private readonly ISmsService _smsService;
        private readonly ITenantManager _tenantManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<RepairManager> _logger;

        public RepairManager(IRepairRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver, IRepairItemRepository repairItemRepository, IPartRepository partRepository, IDevicePasswordEncryptor passwordEncryptor, IFeatureAccessService featureAccess, IAutoNotificationService autoNotification, ISmsService smsService, ITenantManager tenantManager, IEmailService emailService, ILogger<RepairManager> logger)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
            _repairItemRepository = repairItemRepository;
            _partRepository = partRepository;
            _passwordEncryptor = passwordEncryptor;
            _featureAccess = featureAccess;
            _repairRepository = repository;
            _autoNotification = autoNotification;
            _smsService = smsService;
            _tenantManager = tenantManager;
            _emailService = emailService;
            _logger = logger;
        }

        public override async Task<RepairReadDto> CreateAsync(RepairCreateDto dto)
        {
            int tenantId = _tenantResolver.GetCurrentTenantId();
            await _featureAccess.EnsureCanAddRepairAsync(tenantId);
            await _featureAccess.EnsureCanAddRepairMonthlyAsync(tenantId);

            dto.DevicePassword = _passwordEncryptor.Encrypt(dto.DevicePassword);

            // Generate unique tracking number with retry on duplicate (race condition safety)
            const int maxRetries = 3;
            for (int attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    Repair entity = _mapper.Map<Repair>(dto);
                    entity.TenantId = tenantId;
                    entity.RepairTrackingNumber = await GenerateTrackingNumberAsync(tenantId);

                    await _repository.AddAsync(entity);
                    await _unitOfWork.CommitAsync();

                    await _featureAccess.IncrementRepairUsageAsync(tenantId);

                    // Auto-notification: Teknisyen'e yeni tamir bildirimi
                    await _autoNotification.SendToRoleAsync(tenantId, TenantRole.Teknisyen,
                        "Yeni Tamir Kayd\u0131",
                        $"Yeni tamir olu\u015fturuldu: {entity.RepairTrackingNumber}",
                        NotificationType.Info,
                        $"/Repair/Edit/{entity.Id}");

                    // Otomatik SMS: Müşteriye tamir kaydı bilgilendirmesi
                    await SendRepairCreatedSmsAsync(entity);

                    return DecryptReadDto(_mapper.Map<RepairReadDto>(entity));
                }
                catch (DbUpdateException ex) when (
                    attempt < maxRetries - 1 &&
                    IsDuplicateKeyException(ex))
                {
                    // Duplicate tracking number due to race condition � detach and retry
                    continue;
                }
            }

            throw new InvalidOperationException("Tamir takip numaras� olu�turulamad�. L�tfen tekrar deneyin.");
        }

        public override async Task<RepairReadDto?> GetByIdAsync(int id)
        {
            RepairReadDto? dto = await base.GetByIdAsync(id);
            return dto is null ? null : DecryptReadDto(dto);
        }

        public override async Task<IEnumerable<RepairReadDto>> GetAllAsync()
        {
            IEnumerable<RepairReadDto> items = await base.GetAllAsync();
            return items.Select(DecryptReadDto);
        }

        public override async Task<IPagedResult<RepairReadDto>> GetPagedAsync(int page, int pageSize)
        {
            IPagedResult<RepairReadDto> paged = await base.GetPagedAsync(page, pageSize);
            IReadOnlyList<RepairReadDto> decrypted = paged.Items.Select(DecryptReadDto).ToList().AsReadOnly();
            return new PagedResult<RepairReadDto>(decrypted, paged.TotalCount, paged.Page, paged.PageSize);
        }

        public override async Task<RepairReadDto> UpdateAsync(RepairUpdateDto dto)
        {
            int id = dto.Id;
            Repair entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Repair bulunamadi. Id: {id}");

            RepairStatus previousStatus = entity.RepairStatus;
            PaymentStatus previousPaymentStatus = entity.PaymentStatus;

            // CHANGE 6: RepairType can only change in BeingRepaired status
            if (dto.RepairType != entity.RepairType &&
                previousStatus != RepairStatus.BeingRepaired)
            {
                dto.RepairType = entity.RepairType;
            }

            dto.DevicePassword = _passwordEncryptor.Encrypt(dto.DevicePassword);
            _mapper.Map(dto, entity);

            // Auto-set CompletedDate when status transitions to Repaired or Delivered
            if (!entity.CompletedDate.HasValue &&
                (entity.RepairStatus == RepairStatus.Repaired || entity.RepairStatus == RepairStatus.Delivered))
            {
                entity.CompletedDate = TTDateTime.Now;
            }

            // Auto-set DeliveredDate when status transitions to Delivered
            if (!entity.DeliveredDate.HasValue && entity.RepairStatus == RepairStatus.Delivered)
            {
                entity.DeliveredDate = TTDateTime.Now;
            }

            // Auto-set PaymentDate when payment transitions from Unpaid to a paid status
            if (previousPaymentStatus == PaymentStatus.Unpaid && entity.PaymentStatus != PaymentStatus.Unpaid)
            {
                entity.PaymentDate = TTDateTime.Now;
            }
            // Clear PaymentDate if payment reverts to Unpaid
            else if (previousPaymentStatus != PaymentStatus.Unpaid && entity.PaymentStatus == PaymentStatus.Unpaid)
            {
                entity.PaymentDate = null;
            }

            IEnumerable<RepairItem> allItems = await _repairItemRepository.GetAllAsync(ri => ri.RepairId == id);
            decimal partsCost = allItems.Sum(ri => ri.Quantity * ri.UnitPurchasePrice);

            

            // Calculate VatAmount & CommissionAmount extracted FROM WITHIN RepairPrice
            // These are internal cost deductions, not additions to the price
            decimal vatPct = entity.VatPercent ?? 0;
            decimal commPct = entity.CommissionPercent ?? 0;
            entity.VatAmount = Math.Round(entity.RepairPrice * vatPct / 100m, 2);
            entity.CommissionAmount = Math.Round(entity.RepairPrice * commPct / 100m, 2);
            entity.TotalCost = partsCost + entity.VatAmount + entity.CommissionAmount;
            entity.TotalProfit = entity.RepairPrice - partsCost - entity.VatAmount - entity.CommissionAmount;

            _repository.Update(entity);
            await _unitOfWork.CommitAsync();

            // Auto-notification: Tamir tamamlandiginda Kasiyer'e bildirim
            if (entity.RepairStatus == RepairStatus.Repaired && previousStatus != RepairStatus.Repaired)
            {
                await _autoNotification.SendToRoleAsync(entity.TenantId, TenantRole.Kasiyer,
                    "Tamir Tamamland\u0131",
                    $"Tamir #{entity.RepairTrackingNumber} tamamland\u0131. Teslim edilmeyi bekliyor.",
                    NotificationType.Success,
                    $"/Repair/Edit/{entity.Id}");

                // Otomatik SMS: Müşteriye tamir tamamlandı bildirimi
                await SendRepairCompletionSmsAsync(entity);
            }

            return DecryptReadDto(_mapper.Map<RepairReadDto>(entity));
        }

        private async Task SendRepairCompletionSmsAsync(Repair entity)
        {
            try
            {
                bool canSendSms = await _featureAccess.CanUseSMSAsync(entity.TenantId);
                if (!canSendSms) return;

                string? customerPhone = entity.Customer?.PhoneNumber;
                string? customerName = entity.Customer?.FullName;
                if (string.IsNullOrWhiteSpace(customerPhone)) return;

                TenantReadDto? tenant = await _tenantManager.GetByIdAsync(entity.TenantId);
                if (tenant == null) return;

                string brandModel = $"{entity.DeviceBrand?.Name} {entity.DeviceModel?.Name}".Trim();
                if (string.IsNullOrEmpty(brandModel)) brandModel = "cihaziniz";

                string message = $"{tenant.CompanyName}: Sn. {customerName}, {brandModel} tamiriniz tamamlandi. Teslim alabilirsiniz. Tel: {tenant.Phone}";

                bool sent = await _smsService.SendSmsAsync(customerPhone, message, "");
                if (sent)
                {
                    await _featureAccess.IncrementSMSUsageAsync(entity.TenantId);
                    _logger.LogInformation("Tamir tamamlandi SMS gonderildi. RepairId={RepairId}, Telefon={Phone}", entity.Id, customerPhone);

                    // Yöneticiye başarılı SMS bildirimi
                    await _autoNotification.SendToRoleAsync(entity.TenantId, TenantRole.Yonetici,
                        "SMS \u0130letildi",
                        $"{customerName} isimli m\u00fc\u015fterinin tamiri tamamland\u0131, SMS ba\u015far\u0131yla iletildi. (Takip: #{entity.RepairTrackingNumber})",
                        NotificationType.Success,
                        $"/Repair/Edit/{entity.Id}");
                }
                else
                {
                    _logger.LogWarning("Tamir tamamlandi SMS gonderilemedi. RepairId={RepairId}, Telefon={Phone}", entity.Id, customerPhone);
                    await SendSmsFailureEmailAsync(entity, customerName, customerPhone, tenant.CompanyName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tamir tamamlandi SMS gonderilirken hata olustu. RepairId={RepairId}", entity.Id);
                await SendSmsFailureEmailAsync(entity, entity.Customer?.FullName, entity.Customer?.PhoneNumber, null);
            }
        }

        private async Task SendSmsFailureEmailAsync(Repair entity, string? customerName, string? customerPhone, string? companyName)
        {
            try
            {
                string subject = $"SMS G\u00f6nderilemedi - Tamir #{entity.RepairTrackingNumber}";
                string body = $"<h3>SMS G\u00f6nderim Ba\u015far\u0131s\u0131z</h3>" +
                    $"<p><strong>Ma\u011faza:</strong> {System.Net.WebUtility.HtmlEncode(companyName ?? "Bilinmiyor")}</p>" +
                    $"<p><strong>M\u00fc\u015fteri:</strong> {System.Net.WebUtility.HtmlEncode(customerName ?? "Bilinmiyor")}</p>" +
                    $"<p><strong>Telefon:</strong> {System.Net.WebUtility.HtmlEncode(customerPhone ?? "Bilinmiyor")}</p>" +
                    $"<p><strong>Tamir Takip No:</strong> #{entity.RepairTrackingNumber}</p>" +
                    $"<p><strong>Tamir ID:</strong> {entity.Id}</p>" +
                    $"<p><strong>Tenant ID:</strong> {entity.TenantId}</p>" +
                    $"<p style='color:#dc2626;'>Tamir tamamland\u0131 SMS'i m\u00fc\u015fteriye iletilemedi. L\u00fctfen kontrol ediniz.</p>";

                await _emailService.SendEmailAsync("ktlyyctrk@gmail.com", subject, body);
                _logger.LogInformation("SMS basarisizlik emaili gonderildi. RepairId={RepairId}", entity.Id);
            }
            catch (Exception emailEx)
            {
                _logger.LogError(emailEx, "SMS basarisizlik emaili gonderilemedi. RepairId={RepairId}", entity.Id);
            }
        }

        private async Task SendRepairCreatedSmsAsync(Repair entity)
        {
            try
            {
                bool canSendSms = await _featureAccess.CanUseSMSAsync(entity.TenantId);
                if (!canSendSms) return;

                // Reload entity with navigation properties (Customer is not loaded after insert)
                Repair? reloaded = await _repository.GetByIdAsync(entity.Id);
                if (reloaded == null) return;

                string? customerPhone = reloaded.Customer?.PhoneNumber;
                string? customerName = reloaded.Customer?.FullName;
                if (string.IsNullOrWhiteSpace(customerPhone)) return;

                TenantReadDto? tenant = await _tenantManager.GetByIdAsync(entity.TenantId);
                if (tenant == null) return;

                string trackingUrl = $"yourdomain.com/t/{entity.RepairTrackingNumber}";
                string message = $"{tenant.CompanyName}: Sn. {customerName}, tamiriniz kaydedildi. Takip: {trackingUrl}";

                bool sent = await _smsService.SendSmsAsync(customerPhone, message, "");
                if (sent)
                {
                    await _featureAccess.IncrementSMSUsageAsync(entity.TenantId);
                    _logger.LogInformation("Tamir olusturma SMS gonderildi. RepairId={RepairId}, Telefon={Phone}", entity.Id, customerPhone);
                }
                else
                {
                    _logger.LogWarning("Tamir olusturma SMS gonderilemedi. RepairId={RepairId}, Telefon={Phone}", entity.Id, customerPhone);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tamir olusturma SMS gonderilirken hata olustu. RepairId={RepairId}", entity.Id);
            }
        }

        private RepairReadDto DecryptReadDto(RepairReadDto dto)
        {
            dto.DevicePassword = _passwordEncryptor.Decrypt(dto.DevicePassword);
            return dto;
        }

        public async Task CancelAsync(int repairId, string cancellationReason)
        {
            Repair entity = await _repository.GetByIdAsync(repairId)
                ?? throw new KeyNotFoundException($"Repair bulunamadi. Id: {repairId}");

            await _unitOfWork.BeginTransactionAsync();
            try
            {
                entity.RepairStatus = RepairStatus.Cancelled;
                entity.CancellationReason = cancellationReason;

                // �deme iptali: gelir hesaplamalar�nda temiz veri i�in s�f�rla
                entity.PaymentStatus = PaymentStatus.Unpaid;
                entity.PaymentDate = null;

                // Stok iadesi: tamirde kullan�lan par�alar� sto�a geri ekle
                IEnumerable<RepairItem> repairItems = await _repairItemRepository.GetAllAsync(ri => ri.RepairId == repairId);
                foreach (RepairItem item in repairItems)
                {
                    Part? part = await _partRepository.GetByIdAsync(item.PartId);
                    if (part != null)
                    {
                        part.StockQuantity += item.Quantity;
                        _partRepository.Update(part);
                    }
                }

                _repository.Update(entity);
                await _unitOfWork.CommitAsync();
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }
        }

        public override async Task DeleteAsync(RepairDeleteDto dto)
        {
            int id = dto.Id;
            Repair entity = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Repair bulunamadi. Id: {id}");

            // Stok iadesi: tamirde kullan�lan par�alar� sto�a geri ekle
            IEnumerable<RepairItem> repairItems = await _repairItemRepository.GetAllAsync(ri => ri.RepairId == id);
            foreach (RepairItem item in repairItems)
            {
                Part? part = await _partRepository.GetByIdAsync(item.PartId);
                if (part != null)
                {
                    part.StockQuantity += item.Quantity;
                    _partRepository.Update(part);
                }
            }

            _repository.Delete(entity);
            await _unitOfWork.CommitAsync();
        }

        public async Task<int> CountByStatusAsync(RepairStatus status)
        {
            return await _repairRepository.CountByStatusAsync(status);
        }

        public async Task<List<RepairDeadlineProjection>> GetActiveDeadlineProjectionsAsync()
        {
            return await _repairRepository.GetActiveDeadlinesAsync();
        }

        public async Task<IEnumerable<RepairReadDto>> GetCompletedInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<Repair> repairs = await _repository.GetAllAsync(r =>
                (r.RepairStatus == RepairStatus.Repaired || r.RepairStatus == RepairStatus.Delivered) &&
                (
                    (r.CompletedDate.HasValue && r.CompletedDate.Value >= startDateUtc && r.CompletedDate.Value < endDateUtc) ||
                    (!r.CompletedDate.HasValue && r.CreatedDate >= startDateUtc && r.CreatedDate < endDateUtc)
                ));
            return repairs.Select(r => DecryptReadDto(_mapper.Map<RepairReadDto>(r)));
        }

        public async Task<IEnumerable<RepairReadDto>> GetPaidInDateRangeAsync(DateTime startDateUtc, DateTime endDateUtc)
        {
            IEnumerable<Repair> repairs = await _repository.GetAllAsync(r =>
                r.PaymentStatus != PaymentStatus.Unpaid &&
                r.RepairStatus != RepairStatus.Cancelled &&
                (
                    (r.PaymentDate.HasValue && r.PaymentDate.Value >= startDateUtc && r.PaymentDate.Value < endDateUtc) ||
                    // Fallback for historical repairs that were paid before PaymentDate was introduced
                    (!r.PaymentDate.HasValue &&
                        (
                            (r.CompletedDate.HasValue && r.CompletedDate.Value >= startDateUtc && r.CompletedDate.Value < endDateUtc) ||
                            (!r.CompletedDate.HasValue && r.CreatedDate >= startDateUtc && r.CreatedDate < endDateUtc)
                        ))
                ));
            return repairs.Select(r => DecryptReadDto(_mapper.Map<RepairReadDto>(r)));
        }

        public async Task<IPagedResult<RepairReadDto>> GetSearchPagedAsync(int page, int pageSize, string? filter, string? status = null, string? searchQuery = null)
        {
            System.Linq.Expressions.Expression<Func<Repair, bool>>? predicate = null;

            if (!string.IsNullOrEmpty(filter))
            {
                DateTime nowUtc = TTDateTime.Now;
                if (filter == "delivery")
                {
                    DateTime deliveryCutoff = nowUtc.AddHours(2);
                    predicate = r => r.RepairStatus != RepairStatus.Delivered &&
                                     r.RepairStatus != RepairStatus.Repaired &&
                                     r.RepairStatus != RepairStatus.Cancelled &&
                                     r.DeliveryDeadline.Year > 1 &&
                                     r.DeliveryDeadline <= deliveryCutoff;
                }
                else
                {
                    // Search by tracking number
                    string search = filter.Trim();
                    predicate = r => r.RepairTrackingNumber != null && r.RepairTrackingNumber.Contains(search);
                }
            }
            else if (!string.IsNullOrEmpty(status))
            {
                predicate = status switch
                {
                    "Waiting" => r => r.RepairStatus == RepairStatus.Pending || r.RepairStatus == RepairStatus.BeingRepaired,
                    "Repaired" => r => r.RepairStatus == RepairStatus.Repaired,
                    "Delivered" => r => r.RepairStatus == RepairStatus.Delivered,
                    "Cancelled" => r => r.RepairStatus == RepairStatus.Cancelled,
                    _ => null
                };
            }

            // Apply text search across customer name, phone, tracking number, device brand/model, and fault description
            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                string q = searchQuery.Trim().ToLower();
                System.Linq.Expressions.Expression<Func<Repair, bool>> searchPredicate = r =>
                    (r.Customer != null && r.Customer.FullName.ToLower().Contains(q)) ||
                    (r.Customer != null && r.Customer.PhoneNumber.Contains(q)) ||
                    (r.RepairTrackingNumber != null && r.RepairTrackingNumber.ToLower().Contains(q)) ||
                    (r.DeviceBrand != null && r.DeviceBrand.Name.ToLower().Contains(q)) ||
                    (r.DeviceModel != null && r.DeviceModel.Name.ToLower().Contains(q)) ||
                    r.FaultDescription.ToLower().Contains(q);

                if (predicate != null)
                {
                    // Combine both predicates with AND
                    var param = System.Linq.Expressions.Expression.Parameter(typeof(Repair), "r");
                    var body = System.Linq.Expressions.Expression.AndAlso(
                        System.Linq.Expressions.Expression.Invoke(predicate, param),
                        System.Linq.Expressions.Expression.Invoke(searchPredicate, param));
                    predicate = System.Linq.Expressions.Expression.Lambda<Func<Repair, bool>>(body, param);
                }
                else
                {
                    predicate = searchPredicate;
                }
            }

            var pagedEntities = await _repository.GetPagedAsync(page, pageSize, predicate);
            var mappedItems = pagedEntities.Items.Select(r => DecryptReadDto(_mapper.Map<RepairReadDto>(r))).ToList();
            
            return new PagedResult<RepairReadDto>(mappedItems, pagedEntities.TotalCount, pagedEntities.Page, pagedEntities.PageSize);
        }

        private async Task<string> GenerateTrackingNumberAsync(int tenantId)
        {
            int maxNumber = await _repairRepository.GetMaxTrackingSequenceAsync(tenantId);
            int next = maxNumber + 1;
            return $"T-{tenantId:D5}-{next:D6}";
        }

        private static bool IsDuplicateKeyException(DbUpdateException ex)
        {
            // SQL Server error 2601 = unique index violation, 2627 = unique constraint violation
            string? message = ex.InnerException?.Message;
            if (message == null) return false;
            return message.Contains("IX_Repairs_TenantId_RepairTrackingNumber") ||
                   message.Contains("Cannot insert duplicate key");
        }
    }
}
