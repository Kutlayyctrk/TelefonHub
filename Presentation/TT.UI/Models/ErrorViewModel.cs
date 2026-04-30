namespace TT.UI.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool IsDevelopment { get; set; }

        public bool ShowRequestId => IsDevelopment && !string.IsNullOrEmpty(RequestId);
    }
}
