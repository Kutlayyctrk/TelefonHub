using Microsoft.AspNetCore.SignalR;
using TT.Application.Services;
using TT.UI.Hubs;

namespace TT.UI.Services
{
    public class SignalRSupportChatNotifier : ISupportChatNotifier
    {
        private readonly IHubContext<SupportChatHub> _hubContext;

        public SignalRSupportChatNotifier(IHubContext<SupportChatHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyNewMessageAsync(int conversationId, int tenantId, int userId, bool isFromAdmin, object messageDto)
        {
            // Notify everyone in the conversation group
            await _hubContext.Clients.Group($"conversation-{conversationId}")
                .SendAsync("ReceiveMessage", messageDto);

            // Also notify the badge/unread count for the other side
            if (isFromAdmin)
            {
                // Admin sent a message ? notify the tenant user
                await _hubContext.Clients.Group($"tenant-user-{tenantId}-{userId}")
                    .SendAsync("UnreadCountUpdated");
            }
            else
            {
                // Tenant sent a message ? notify admins
                await _hubContext.Clients.Group("admins")
                    .SendAsync("AdminUnreadCountUpdated");
            }
        }

        public async Task NotifyUnreadCountAsync(int tenantId, int userId, int count)
        {
            await _hubContext.Clients.Group($"tenant-user-{tenantId}-{userId}")
                .SendAsync("UnreadCountUpdated");
        }

        public async Task NotifyAdminUnreadCountAsync(int count)
        {
            await _hubContext.Clients.Group("admins")
                .SendAsync("AdminUnreadCountUpdated");
        }
    }
}
