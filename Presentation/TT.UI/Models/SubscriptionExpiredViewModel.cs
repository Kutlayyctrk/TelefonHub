namespace TT.UI.Models
{
    public class SubscriptionExpiredViewModel
    {
        public string CompanyName { get; set; } = "";
        public bool IsTrial { get; set; } = true;
        public DateTime ExpiredDate { get; set; }
        public string? PlanName { get; set; }
        public int TrialDays { get; set; } = 3;
        public string SupportEmail { get; set; } = "info@yourdomain.com";
        public string SupportPhone { get; set; } = "+90 537 918 55 94";
    }
}
