namespace TT.Domain.Entities
{
    public class NotificationRead
    {
        public int Id { get; set; }
        public int NotificationId { get; set; }
        public int UserId { get; set; }
        public DateTime ReadDate { get; set; }

        // Navigation Properties
        public virtual Notification Notification { get; set; } = null!;
        public virtual ApplicationUser User { get; set; } = null!;
    }
}
