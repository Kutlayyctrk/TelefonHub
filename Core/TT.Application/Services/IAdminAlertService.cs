namespace TT.Application.Services
{
    public interface IAdminAlertService
    {
        Task SendAlertAsync(string subject, string eventTitle, string details);
    }
}
