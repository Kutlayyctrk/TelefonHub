using Microsoft.EntityFrameworkCore;
using TT.Application.DTOs.Public;
using TT.Application.Services;
using TT.Domain.Enums;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class PublicRepairTrackingService : IPublicRepairTrackingService
    {
        private readonly AppDbContext _context;

        public PublicRepairTrackingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PublicRepairTrackingDto?> GetRepairByTrackingAsync(string trackingNumber, string lastFourDigits)
        {
            if (string.IsNullOrWhiteSpace(trackingNumber) || string.IsNullOrWhiteSpace(lastFourDigits) || lastFourDigits.Length != 4)
                return null;

            // Intentional: public endpoint — bypass tenant query filter
            var result = await _context.Repairs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(r => r.Tenant)
                .Include(r => r.Customer)
                .Include(r => r.DeviceBrand)
                .Include(r => r.DeviceModel)
                .Where(r => r.RepairTrackingNumber == trackingNumber
                         && r.Status != DataStatus.Passive)
                .Select(r => new
                {
                    r.RepairTrackingNumber,
                    r.Tenant.CompanyName,
                    CompanyPhone = r.Tenant.Phone,
                    DeviceBrand = r.DeviceBrand != null ? r.DeviceBrand.Name : null,
                    DeviceModel = r.DeviceModel != null ? r.DeviceModel.Name : null,
                    r.FaultDescription,
                    r.RepairStatus,
                    r.CreatedDate,
                    r.DeliveryDeadline,
                    r.CompletedDate,
                    r.DeliveredDate,
                    CustomerPhone = r.Customer.PhoneNumber
                })
                .FirstOrDefaultAsync();

            if (result == null)
                return null;

            // Security: verify last 4 digits of customer phone
            string normalizedPhone = new string(result.CustomerPhone.Where(char.IsDigit).ToArray());
            if (normalizedPhone.Length < 4)
                return null;

            string actualLastFour = normalizedPhone[^4..];
            if (actualLastFour != lastFourDigits)
                return null;

            return new PublicRepairTrackingDto
            {
                TrackingNumber = result.RepairTrackingNumber ?? string.Empty,
                CompanyName = result.CompanyName,
                CompanyPhone = result.CompanyPhone,
                DeviceBrand = result.DeviceBrand,
                DeviceModel = result.DeviceModel,
                FaultDescription = result.FaultDescription,
                RepairStatus = result.RepairStatus,
                CreatedDate = result.CreatedDate,
                DeliveryDeadline = result.DeliveryDeadline,
                CompletedDate = result.CompletedDate,
                DeliveredDate = result.DeliveredDate
            };
        }
    }
}
