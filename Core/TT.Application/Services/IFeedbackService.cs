using TT.Application.DTOs.Feedback;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface IFeedbackService
    {
        Task<int> CreateFeedbackAsync(int tenantId, int userId, FeedbackCreateDto dto);
        Task<FeedbackDashboardDto> GetDashboardAsync(FeedbackType? typeFilter, FeedbackStatus? statusFilter);
        Task<FeedbackReadDto?> GetFeedbackAsync(int feedbackId);
        Task MarkAsReadAsync(int feedbackId);
    }
}
