namespace TT.Application.Services
{
    public class TenantFeatureSummaryDto
    {
        public string PlanName { get; set; } = string.Empty;
        public int MaxUsers { get; set; }
        public int MaxCustomers { get; set; }
        public int MaxRepairs { get; set; }
        public int MaxBranches { get; set; }
        public int MaxSalesPersonnel { get; set; }
        public bool HasReports { get; set; }
        public bool HasDetailedReports { get; set; }
        public bool HasExpenseManagement { get; set; }
        public bool HasStaffRoles { get; set; }
        public bool HasStaffGoals { get; set; }
        public bool PrioritySupport { get; set; }
        public bool HasMobileBarcodeSales { get; set; }
        public bool HasSuspiciousTransaction { get; set; }
        public int? MaxBarcodeLabels { get; set; }
        public int? MaxSMS { get; set; }
        public int? MaxPDFCatalogs { get; set; }
        public int CurrentRepairsThisMonth { get; set; }
        public int CurrentBarcodesThisMonth { get; set; }
        public int CurrentSMSThisMonth { get; set; }
        public int CurrentPDFsThisMonth { get; set; }
        public int CurrentUsers { get; set; }
        public int CurrentSalesPersonnel { get; set; }

        // Convenience computed properties for sidebar/UI
        public bool HasBarcodeAccess => MaxBarcodeLabels != null;
        public bool HasSMSAccess => MaxSMS != null;
        public bool HasPDFCatalogAccess => MaxPDFCatalogs != null;
    }
}
