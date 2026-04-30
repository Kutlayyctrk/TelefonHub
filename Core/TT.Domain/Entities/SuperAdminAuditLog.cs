namespace TT.Domain.Entities
{
    public class SuperAdminAuditLog
    {
        public int Id { get; set; }
        public int SuperAdminUserId { get; set; }
        public string SuperAdminEmail { get; set; } = string.Empty;
        public int TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
