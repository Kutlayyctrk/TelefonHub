using System.ComponentModel.DataAnnotations;
using TT.Domain.Enums;

namespace TT.UI.Models
{
    public class SendNotificationViewModel
    {
        [Required(ErrorMessage = "Baþlýk zorunludur.")]
        [MaxLength(200, ErrorMessage = "Baþlýk en fazla 200 karakter olabilir.")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Mesaj zorunludur.")]
        [MaxLength(2000, ErrorMessage = "Mesaj en fazla 2000 karakter olabilir.")]
        public string Message { get; set; }

        public NotificationType Type { get; set; }
        public NotificationTargetType TargetType { get; set; }
        public int? TargetTenantId { get; set; }
        public TenantRole? TargetRole { get; set; }
    }
}
