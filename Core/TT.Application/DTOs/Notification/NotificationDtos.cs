using TT.Domain.Enums;

namespace TT.Application.DTOs.Notification
{
    public class NotificationCreateDto
    {
        public string Title { get; set; }
        public string Message { get; set; }
        public NotificationType Type { get; set; }
        public NotificationTargetType TargetType { get; set; }
        public int? TargetTenantId { get; set; }
        public TenantRole? TargetRole { get; set; }
        public string? Url { get; set; }
    }

    public class NotificationReadDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotificationType Type { get; set; }
        public NotificationTargetType TargetType { get; set; }
        public int? TargetTenantId { get; set; }
        public string? TargetTenantName { get; set; }
        public TenantRole? TargetRole { get; set; }
        public string? Url { get; set; }
        public DateTime CreatedDate { get; set; }
        public int ReadCount { get; set; }
        public bool IsRead { get; set; }
    }

    public class NotificationBellDto
    {
        public int UnreadCount { get; set; }
        public List<NotificationReadDto> RecentNotifications { get; set; } = new();
    }
}
