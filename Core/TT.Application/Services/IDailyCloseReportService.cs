using TT.Application.DTOs.DailyClose;

namespace TT.Application.Services
{
    public interface IDailyCloseReportService
    {
        Task<DailyCloseReportResult> GetDailyCloseSummariesAsync(DateTime startDateUtc, DateTime endDateUtc);
        Task<DailyCloseDetailResult> GetDailyCloseDetailAsync(DateTime dateUtc);
    }
}
