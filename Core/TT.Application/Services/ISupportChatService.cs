using TT.Application.DTOs.Support;
using TT.Domain.Enums;

namespace TT.Application.Services
{
    public interface ISupportChatService
    {
        // Tenant taraf\u0131
        Task<int> CreateConversationAsync(int tenantId, int userId, SupportConversationCreateDto dto);
        Task SendMessageAsync(int conversationId, int userId, bool isFromAdmin, string message);
        Task<List<SupportConversationListDto>> GetTenantConversationsAsync(int tenantId, int userId);
        Task<SupportConversationDetailDto?> GetConversationDetailAsync(int conversationId, int tenantId, int userId);
        Task<int> GetUnreadCountForTenantAsync(int tenantId, int userId);
        Task MarkConversationAsReadByTenantAsync(int conversationId, int tenantId, int userId);
        Task<bool> IsConversationOwnedByUserAsync(int conversationId, int tenantId, int userId);

        /// <summary>SuperAdmin (SignalR): konu\u015fma var ve silinmemi\u015f.</summary>
        Task<bool> IsConversationActiveAsync(int conversationId);

        // SuperAdmin taraf\u0131
        Task<SupportDashboardDto> GetAdminDashboardAsync(SupportConversationStatus? statusFilter);
        Task<SupportConversationDetailDto?> GetConversationDetailForAdminAsync(int conversationId);
        Task SendAdminMessageAsync(int conversationId, int adminUserId, string message);
        Task CloseConversationAsync(int conversationId, int adminUserId);
        Task ReopenConversationAsync(int conversationId);
        Task<int> GetUnreadCountForAdminAsync();
        Task MarkConversationAsReadByAdminAsync(int conversationId);

        // Polling
        Task<List<SupportMessageReadDto>> GetNewMessagesAsync(int conversationId, int lastMessageId);
    }
}
