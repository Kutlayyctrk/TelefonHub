using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ITargetService
    {
        Task<TargetPageDto> GetTargetPageDataAsync(int tenantId, int month, int year);
        Task SaveTargetAsync(int tenantId, SaveTargetRequestDto request);
        Task<DailyTargetDto> GetDailyTargetDataAsync(int tenantId, DateTime today);
    }
}
