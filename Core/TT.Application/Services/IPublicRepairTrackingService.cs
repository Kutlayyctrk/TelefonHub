using TT.Application.DTOs.Public;

namespace TT.Application.Services
{
    public interface IPublicRepairTrackingService
    {
        /// <summary>
        /// Validates that the tracking number exists and the phone's last 4 digits match the customer.
        /// Returns the public repair info if valid, null otherwise.
        /// </summary>
        Task<PublicRepairTrackingDto?> GetRepairByTrackingAsync(string trackingNumber, string lastFourDigits);
    }
}
