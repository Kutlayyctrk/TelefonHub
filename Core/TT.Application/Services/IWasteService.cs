using TT.Application.DTOs.Waste;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface IWasteService
    {
        Task<WasteRecordReadDto> CreateAsync(WasteRecordCreateDto dto, int createdByUserId);
        Task<WasteRecordReadDto> ApproveAsync(int id, int approvedByUserId);
        Task<WasteRecordReadDto> RejectAsync(int id, int approvedByUserId, string? rejectionNote);
        Task<IEnumerable<WasteRecordReadDto>> GetAllAsync();
        Task<IEnumerable<WasteRecordReadDto>> GetFilteredAsync(WasteStatus? status, DateTime? startDate, DateTime? endDate, string? itemType);
        Task<WasteRecordReadDto?> GetByIdAsync(int id);
    }
}
