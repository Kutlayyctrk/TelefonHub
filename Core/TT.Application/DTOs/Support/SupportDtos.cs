using System.ComponentModel.DataAnnotations;

using TT.Domain.Enums;

namespace TT.Application.DTOs.Support
{
    public class SupportConversationCreateDto
    {
        [Required(ErrorMessage = "Konu alan\u0131 zorunludur.")]
        [MaxLength(200, ErrorMessage = "Konu en fazla 200 karakter olabilir.")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mesaj alan\u0131 zorunludur.")]
        [MaxLength(2000, ErrorMessage = "Mesaj en fazla 2000 karakter olabilir.")]
        public string Message { get; set; } = string.Empty;
    }

    public class SupportMessageSendDto
    {
        public int ConversationId { get; set; }

        [Required(ErrorMessage = "Mesaj alan\u0131 zorunludur.")]
        [MaxLength(2000, ErrorMessage = "Mesaj en fazla 2000 karakter olabilir.")]
        public string Message { get; set; } = string.Empty;
    }

    public class SupportConversationListDto
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public SupportConversationStatus ConversationStatus { get; set; }
        public DateTime LastMessageDate { get; set; }
        public DateTime CreatedDate { get; set; }
        public int UnreadCount { get; set; }

        // SuperAdmin taraf\u0131nda g\u00f6r\u00fcnecek tenant bilgileri
        public int TenantId { get; set; }
        public string? TenantCompanyName { get; set; }
    }

    public class SupportMessageReadDto
    {
        public int Id { get; set; }
        public int SenderUserId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public bool IsFromAdmin { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class SupportConversationDetailDto
    {
        public int Id { get; set; }
        public string Subject { get; set; } = string.Empty;
        public SupportConversationStatus ConversationStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public int TenantId { get; set; }
        public string? TenantCompanyName { get; set; }
        public string? CreatedByUserName { get; set; }
        public List<SupportMessageReadDto> Messages { get; set; } = new();
    }

    public class SupportDashboardDto
    {
        public int TotalConversations { get; set; }
        public int OpenConversations { get; set; }
        public int WaitingForAdminCount { get; set; }
        public List<SupportConversationListDto> Conversations { get; set; } = new();
    }

    public class SupportUnreadCountDto
    {
        public int UnreadCount { get; set; }
    }
}
