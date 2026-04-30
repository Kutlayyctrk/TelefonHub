using System.ComponentModel.DataAnnotations;
using TT.Domain.Enums;

namespace TT.Application.DTOs.Feedback
{
    public class FeedbackCreateDto
    {
        public FeedbackType Type { get; set; }

        [Required(ErrorMessage = "Mesaj alaný zorunludur.")]
        [MaxLength(2000, ErrorMessage = "Mesaj en fazla 2000 karakter olabilir.")]
        public string Message { get; set; } = string.Empty;
    }

    public class FeedbackReadDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string? TenantCompanyName { get; set; }
        public string? TenantEmail { get; set; }
        public string? SubmittedByUserName { get; set; }
        public FeedbackType Type { get; set; }
        public string Message { get; set; } = string.Empty;
        public FeedbackStatus FeedbackStatus { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class FeedbackDashboardDto
    {
        public int TotalCount { get; set; }
        public int NewCount { get; set; }
        public int ComplaintCount { get; set; }
        public int SuggestionCount { get; set; }
        public List<FeedbackReadDto> Feedbacks { get; set; } = new();
    }
}
