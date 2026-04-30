using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TT.Application.Services;
using TT.Domain.Constants;

namespace TT.UI.Hubs
{
    [Authorize]
    public class SupportChatHub : Hub
    {
        private readonly ISupportChatService _supportChat;

        public SupportChatHub(ISupportChatService supportChat)
        {
            _supportChat = supportChat;
        }

        public async Task JoinConversation(int conversationId)
        {
            await EnsureCanUseConversationGroupAsync(conversationId);
            await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation-{conversationId}");
        }

        public async Task LeaveConversation(int conversationId)
        {
            await EnsureCanUseConversationGroupAsync(conversationId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation-{conversationId}");
        }

        private async Task EnsureCanUseConversationGroupAsync(int conversationId)
        {
            if (Context.User == null)
                throw new HubException("Oturum ge\u00e7ersiz.");

            bool isSuperAdmin = Context.User.IsInRole(RoleConstants.SuperAdmin);
            if (isSuperAdmin)
            {
                if (!await _supportChat.IsConversationActiveAsync(conversationId))
                    throw new HubException("Konu\u015fma bulunamad\u0131 veya eri\u015filemez.");
                return;
            }

            string? tenantIdStr = Context.User.FindFirst(ClaimConstants.TenantId)?.Value;
            string? userIdStr = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(tenantIdStr) || !int.TryParse(tenantIdStr, out int tenantId) || tenantId <= 0)
                throw new HubException("Oturum ge\u00e7ersiz.");
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
                throw new HubException("Oturum ge\u00e7ersiz.");

            if (!await _supportChat.IsConversationOwnedByUserAsync(conversationId, tenantId, userId))
                throw new HubException("Bu konu\u015fmaya eri\u015fim yetkiniz yok.");
        }

        public override async Task OnConnectedAsync()
        {
            bool isSuperAdmin = Context.User?.IsInRole(RoleConstants.SuperAdmin) ?? false;
            if (isSuperAdmin)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
            }
            else
            {
                string? tenantId = Context.User?.FindFirst(ClaimConstants.TenantId)?.Value;
                string? userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(tenantId) && !string.IsNullOrEmpty(userId))
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant-user-{tenantId}-{userId}");
                }
            }

            await base.OnConnectedAsync();
        }
    }
}
