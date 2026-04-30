namespace TT.Application.Services
{
    public interface ISupportChatNotifier
    {
        Task NotifyNewMessageAsync(int conversationId, int tenantId, int userId, bool isFromAdmin, object messageDto);
        Task NotifyUnreadCountAsync(int tenantId, int userId, int count);
        Task NotifyAdminUnreadCountAsync(int count);
    }
}
