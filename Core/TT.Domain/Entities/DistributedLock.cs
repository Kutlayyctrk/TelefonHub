using System.ComponentModel.DataAnnotations;

namespace TT.Domain.Entities
{
    /// <summary>
    /// Daðýtýk kilit (distributed lock) mekanizmasý. Birden fazla uygulama instance'ý veya
    /// sunucu arasýnda kritik iþlemlerin (örn: barkod üretimi, raporlama) ayný anda
    /// çalýþmasýný engeller. Veritabaný tabanlý kilit yönetimi saðlar.
    /// </summary>
    public class DistributedLock
    {
        [Key]
        [MaxLength(256)]
        public string LockName { get; set; } = null!;

        [MaxLength(256)]
        public string? HeldBy { get; set; }

        public DateTime AcquiredAt { get; set; }

        public DateTime ExpiresAt { get; set; }
    }
}
