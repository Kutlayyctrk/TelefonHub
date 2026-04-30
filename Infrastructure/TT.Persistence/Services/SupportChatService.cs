using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TT.Application.DTOs.Support;
using TT.Application.Services;
using TT.Domain.Entities;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Services
{
    public class SupportChatService : ISupportChatService
    {
        private const string AdminNotificationEmail = "ktlyyctrk@gmail.com";

        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<SupportChatService> _logger;
        private readonly ISupportChatNotifier _chatNotifier;

        public SupportChatService(AppDbContext context, IEmailService emailService, ILogger<SupportChatService> logger, ISupportChatNotifier chatNotifier)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
            _chatNotifier = chatNotifier;
        }

        // ?? Tenant Taraf\u0131 ??????????????????????????????????????

        public async Task<int> CreateConversationAsync(int tenantId, int userId, SupportConversationCreateDto dto)
        {
            var conversation = new SupportConversation
            {
                TenantId = tenantId,
                Subject = dto.Subject.Trim(),
                ConversationStatus = SupportConversationStatus.WaitingForAdmin,
                CreatedByUserId = userId,
                LastMessageDate = TTDateTime.Now,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.SupportConversations.Add(conversation);
            await _context.SaveChangesAsync();

            var message = new SupportMessage
            {
                ConversationId = conversation.Id,
                SenderUserId = userId,
                IsFromAdmin = false,
                Message = dto.Message.Trim(),
                IsRead = false,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.SupportMessages.Add(message);
            await _context.SaveChangesAsync();

            // Yeni konuþma açýldýðýnda admin'e e-posta bildirim gönder
            var tenantName = await _context.Tenants
                .IgnoreQueryFilters()
                .Where(t => t.Id == tenantId)
                .Select(t => t.CompanyName)
                .FirstOrDefaultAsync() ?? "Bilinmeyen";

            var preview = dto.Message.Trim().Length > 300 ? dto.Message.Trim()[..300] + "..." : dto.Message.Trim();
            var subjectTrimmed = dto.Subject.Trim();
            var convId = conversation.Id;

            _ = Task.Run(async () =>
            {
                try
                {
                    await _emailService.SendSupportNotificationEmailAsync(
                        AdminNotificationEmail, tenantName, subjectTrimmed, preview, "Yeni Destek Talebi");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Destek talebi e-posta bildirimi gönderilemedi. ConversationId={ConversationId}", convId);
                }
            });

            return conversation.Id;
        }

        public async Task SendMessageAsync(int conversationId, int userId, bool isFromAdmin, string message)
        {
            // IgnoreQueryFilters: SuperAdmin farkl\u0131 tenant'a ait konu\u015fmaya mesaj g\u00f6nderebilmeli
            var conversation = await _context.SupportConversations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == conversationId && x.Status != DataStatus.Passive);

            if (conversation == null)
                throw new InvalidOperationException("Konu\u015fma bulunamad\u0131.");

            if (conversation.ConversationStatus == SupportConversationStatus.Closed)
                throw new InvalidOperationException("Kapat\u0131lm\u0131\u015f bir konu\u015fmaya mesaj g\u00f6nderilemez.");

            var msg = new SupportMessage
            {
                ConversationId = conversationId,
                SenderUserId = userId,
                IsFromAdmin = isFromAdmin,
                Message = message.Trim(),
                IsRead = false,
                CreatedDate = TTDateTime.Now,
                Status = DataStatus.Inserted
            };

            _context.SupportMessages.Add(msg);

            conversation.LastMessageDate = TTDateTime.Now;
            conversation.UpdatedDate = TTDateTime.Now;
            conversation.Status = DataStatus.Updated;
            conversation.ConversationStatus = isFromAdmin
                ? SupportConversationStatus.WaitingForTenant
                : SupportConversationStatus.WaitingForAdmin;

            await _context.SaveChangesAsync();

            // Push via SignalR
            var senderUser = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? "Destek Ekibi";

            var msgDto = new
            {
                id = msg.Id,
                senderUserId = msg.SenderUserId,
                senderName = isFromAdmin ? "Destek Ekibi" : senderUser,
                isFromAdmin = msg.IsFromAdmin,
                message = msg.Message,
                isRead = msg.IsRead,
                createdDate = msg.CreatedDate
            };

            try
            {
                await _chatNotifier.NotifyNewMessageAsync(
                    conversationId,
                    conversation.TenantId,
                    conversation.CreatedByUserId,
                    isFromAdmin,
                    msgDto);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SignalR bildirim gonderilemedi. ConversationId={ConversationId}", conversationId);
            }
        }

        public async Task<List<SupportConversationListDto>> GetTenantConversationsAsync(int tenantId, int userId)
        {
            return await _context.SupportConversations
                .Where(x => x.TenantId == tenantId
                    && x.CreatedByUserId == userId
                    && x.Status != DataStatus.Passive
                    && x.ConversationStatus != SupportConversationStatus.Closed)
                .OrderByDescending(x => x.LastMessageDate)
                .Select(x => new SupportConversationListDto
                {
                    Id = x.Id,
                    Subject = x.Subject,
                    ConversationStatus = x.ConversationStatus,
                    LastMessageDate = x.LastMessageDate,
                    CreatedDate = x.CreatedDate,
                    TenantId = x.TenantId,
                    UnreadCount = x.Messages.Count(m =>
                        m.IsFromAdmin && !m.IsRead && m.Status != DataStatus.Passive)
                })
                .ToListAsync();
        }

        public async Task<SupportConversationDetailDto?> GetConversationDetailAsync(int conversationId, int tenantId, int userId)
        {
            var conversation = await _context.SupportConversations
                .Include(x => x.Tenant)
                .Include(x => x.CreatedByUser)
                .FirstOrDefaultAsync(x => x.Id == conversationId
                    && x.TenantId == tenantId
                    && x.CreatedByUserId == userId
                    && x.Status != DataStatus.Passive
                    && x.ConversationStatus != SupportConversationStatus.Closed);

            if (conversation == null) return null;

            var messages = await _context.SupportMessages
                .IgnoreQueryFilters()
                .Where(m => m.ConversationId == conversationId && m.Status != DataStatus.Passive)
                .OrderBy(m => m.CreatedDate)
                .Select(m => new SupportMessageReadDto
                {
                    Id = m.Id,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.IsFromAdmin ? "Destek Ekibi" : m.SenderUser.FullName,
                    IsFromAdmin = m.IsFromAdmin,
                    Message = m.Message,
                    IsRead = m.IsRead,
                    CreatedDate = m.CreatedDate
                })
                .ToListAsync();

            return new SupportConversationDetailDto
            {
                Id = conversation.Id,
                Subject = conversation.Subject,
                ConversationStatus = conversation.ConversationStatus,
                CreatedDate = conversation.CreatedDate,
                TenantId = conversation.TenantId,
                TenantCompanyName = conversation.Tenant?.CompanyName,
                CreatedByUserName = conversation.CreatedByUser?.FullName,
                Messages = messages
            };
        }

        public async Task<int> GetUnreadCountForTenantAsync(int tenantId, int userId)
        {
            return await _context.SupportMessages
                .Where(m => m.Conversation.TenantId == tenantId
                    && m.Conversation.CreatedByUserId == userId
                    && m.IsFromAdmin
                    && !m.IsRead
                    && m.Status != DataStatus.Passive
                    && m.Conversation.Status != DataStatus.Passive
                    && m.Conversation.ConversationStatus != SupportConversationStatus.Closed)
                .CountAsync();
        }

        public async Task MarkConversationAsReadByTenantAsync(int conversationId, int tenantId, int userId)
        {
            var unreadMessages = await _context.SupportMessages
                .Where(m => m.ConversationId == conversationId
                    && m.IsFromAdmin
                    && !m.IsRead
                    && m.Status != DataStatus.Passive
                    && m.Conversation.TenantId == tenantId
                    && m.Conversation.CreatedByUserId == userId)
                .ToListAsync();

            foreach (var msg in unreadMessages)
            {
                msg.IsRead = true;
                msg.ReadDate = TTDateTime.Now;
                msg.UpdatedDate = TTDateTime.Now;
                msg.Status = DataStatus.Updated;
            }

            if (unreadMessages.Count > 0)
                await _context.SaveChangesAsync();
        }

        // ?? SuperAdmin Taraf\u0131 ?????????????????????????????????

        public async Task<SupportDashboardDto> GetAdminDashboardAsync(SupportConversationStatus? statusFilter)
        {
            // Intentional: SuperAdmin-only operation \u2014 must see all conversations across tenants
            IQueryable<SupportConversation> query = _context.SupportConversations
                .IgnoreQueryFilters()
                .Where(x => x.Status != DataStatus.Passive);

            if (statusFilter.HasValue)
                query = query.Where(x => x.ConversationStatus == statusFilter.Value);

            var conversations = await query
                .OrderByDescending(x => x.LastMessageDate)
                .Select(x => new SupportConversationListDto
                {
                    Id = x.Id,
                    Subject = x.Subject,
                    ConversationStatus = x.ConversationStatus,
                    LastMessageDate = x.LastMessageDate,
                    CreatedDate = x.CreatedDate,
                    TenantId = x.TenantId,
                    TenantCompanyName = x.Tenant.CompanyName,
                    UnreadCount = x.Messages.Count(m =>
                        !m.IsFromAdmin && !m.IsRead && m.Status != DataStatus.Passive)
                })
                .ToListAsync();

            // Intentional: SuperAdmin-only operation \u2014 unfiltered counts for stat cards
            var allConversations = await _context.SupportConversations
                .IgnoreQueryFilters()
                .Where(x => x.Status != DataStatus.Passive)
                .Select(x => x.ConversationStatus)
                .ToListAsync();

            return new SupportDashboardDto
            {
                TotalConversations = allConversations.Count,
                OpenConversations = allConversations.Count(s => s != SupportConversationStatus.Closed),
                WaitingForAdminCount = allConversations.Count(s => s == SupportConversationStatus.WaitingForAdmin),
                Conversations = conversations
            };
        }

        public async Task<SupportConversationDetailDto?> GetConversationDetailForAdminAsync(int conversationId)
        {
            // Intentional: SuperAdmin-only operation \u2014 must access any conversation by ID
            var conversation = await _context.SupportConversations
                .IgnoreQueryFilters()
                .Include(x => x.Tenant)
                .Include(x => x.CreatedByUser)
                .FirstOrDefaultAsync(x => x.Id == conversationId && x.Status != DataStatus.Passive);

            if (conversation == null) return null;

            var messages = await _context.SupportMessages
                .IgnoreQueryFilters()
                .Where(m => m.ConversationId == conversationId && m.Status != DataStatus.Passive)
                .OrderBy(m => m.CreatedDate)
                .Select(m => new SupportMessageReadDto
                {
                    Id = m.Id,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.IsFromAdmin ? "Destek Ekibi" : m.SenderUser.FullName,
                    IsFromAdmin = m.IsFromAdmin,
                    Message = m.Message,
                    IsRead = m.IsRead,
                    CreatedDate = m.CreatedDate
                })
                .ToListAsync();

            return new SupportConversationDetailDto
            {
                Id = conversation.Id,
                Subject = conversation.Subject,
                ConversationStatus = conversation.ConversationStatus,
                CreatedDate = conversation.CreatedDate,
                TenantId = conversation.TenantId,
                TenantCompanyName = conversation.Tenant?.CompanyName,
                CreatedByUserName = conversation.CreatedByUser?.FullName,
                Messages = messages
            };
        }

        public async Task SendAdminMessageAsync(int conversationId, int adminUserId, string message)
        {
            await SendMessageAsync(conversationId, adminUserId, true, message);
        }

        public async Task CloseConversationAsync(int conversationId, int adminUserId)
        {
            // Intentional: SuperAdmin-only operation
            var conversation = await _context.SupportConversations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == conversationId && x.Status != DataStatus.Passive);

            if (conversation == null)
                throw new InvalidOperationException("Konu\u015fma bulunamad\u0131.");

            conversation.ConversationStatus = SupportConversationStatus.Closed;
            conversation.ClosedByUserId = adminUserId;
            conversation.ClosedDate = TTDateTime.Now;
            conversation.UpdatedDate = TTDateTime.Now;
            conversation.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();
        }

        public async Task ReopenConversationAsync(int conversationId)
        {
            // Intentional: SuperAdmin-only operation
            var conversation = await _context.SupportConversations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == conversationId && x.Status != DataStatus.Passive);

            if (conversation == null)
                throw new InvalidOperationException("Konu\u015fma bulunamad\u0131.");

            conversation.ConversationStatus = SupportConversationStatus.Open;
            conversation.ClosedByUserId = null;
            conversation.ClosedDate = null;
            conversation.UpdatedDate = TTDateTime.Now;
            conversation.Status = DataStatus.Updated;

            await _context.SaveChangesAsync();
        }

        public async Task<int> GetUnreadCountForAdminAsync()
        {
            // Intentional: SuperAdmin-only operation \u2014 count unread tenant messages
            return await _context.SupportMessages
                .IgnoreQueryFilters()
                .Where(m => !m.IsFromAdmin
                    && !m.IsRead
                    && m.Status != DataStatus.Passive
                    && m.Conversation.Status != DataStatus.Passive
                    && m.Conversation.ConversationStatus != SupportConversationStatus.Closed)
                .CountAsync();
        }

        public async Task MarkConversationAsReadByAdminAsync(int conversationId)
        {
            // Intentional: SuperAdmin-only operation
            var unreadMessages = await _context.SupportMessages
                .IgnoreQueryFilters()
                .Where(m => m.ConversationId == conversationId
                    && !m.IsFromAdmin
                    && !m.IsRead
                    && m.Status != DataStatus.Passive)
                .ToListAsync();

            foreach (var msg in unreadMessages)
            {
                msg.IsRead = true;
                msg.ReadDate = TTDateTime.Now;
                msg.UpdatedDate = TTDateTime.Now;
                msg.Status = DataStatus.Updated;
            }

            if (unreadMessages.Count > 0)
                await _context.SaveChangesAsync();
        }

        public async Task<bool> IsConversationOwnedByUserAsync(int conversationId, int tenantId, int userId)
        {
            return await _context.SupportConversations
                .AnyAsync(x => x.Id == conversationId
                    && x.TenantId == tenantId
                    && x.CreatedByUserId == userId
                    && x.Status != DataStatus.Passive);
        }

        public async Task<bool> IsConversationActiveAsync(int conversationId)
        {
            return await _context.SupportConversations
                .IgnoreQueryFilters()
                .AnyAsync(x => x.Id == conversationId && x.Status != DataStatus.Passive);
        }

        // ?? Polling ?????????????????????????????????????????????

        public async Task<List<SupportMessageReadDto>> GetNewMessagesAsync(int conversationId, int lastMessageId)
        {
            return await _context.SupportMessages
                .IgnoreQueryFilters()
                .Where(m => m.ConversationId == conversationId
                    && m.Id > lastMessageId
                    && m.Status != DataStatus.Passive)
                .OrderBy(m => m.CreatedDate)
                .Select(m => new SupportMessageReadDto
                {
                    Id = m.Id,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.IsFromAdmin ? "Destek Ekibi" : m.SenderUser.FullName,
                    IsFromAdmin = m.IsFromAdmin,
                    Message = m.Message,
                    IsRead = m.IsRead,
                    CreatedDate = m.CreatedDate
                })
                .ToListAsync();
        }
    }
}
