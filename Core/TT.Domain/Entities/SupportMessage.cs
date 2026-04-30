using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class SupportMessage : BaseEntity
    {
        public int ConversationId { get; set; }
        public int SenderUserId { get; set; }
        public bool IsFromAdmin { get; set; }
        public string Message { get; set; } = default!;
        public bool IsRead { get; set; }
        public DateTime? ReadDate { get; set; }

        // Navigation Properties
        public virtual SupportConversation Conversation { get; set; } = null!;
        public virtual ApplicationUser SenderUser { get; set; } = null!;
    }
}
