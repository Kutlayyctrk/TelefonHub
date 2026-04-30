using TT.Application.DTOs.PromoCode;

namespace TT.Application.Services
{
    public interface IPromoCodeService
    {
        Task<IEnumerable<PromoCodeReadDto>> GetAllAsync();
        Task<PromoCodeReadDto> CreateAsync(PromoCodeCreateDto dto);
        Task DeleteAsync(int id);
        Task<PromoCodeValidationResultDto> ValidateAsync(string code, decimal originalPrice);
        Task RecordUsageAsync(string code, int tenantId);
    }
}
