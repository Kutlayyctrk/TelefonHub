using TT.Domain.Entities.Common;

namespace TT.Domain.Entities
{
    public class TodoItem : BaseEntity, ITenantEntity
    {
        public int TenantId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? DueDate { get; set; }
        public string? CreatedByUserId { get; set; }

        // Navigation
        public virtual Tenant Tenant { get; set; } = null!;
    }
}
