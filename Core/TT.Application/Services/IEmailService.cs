using System.Threading.Tasks;

namespace TT.Application.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);
        Task SendActivationEmailAsync(string to, string confirmationLink);
        Task SendPasswordResetEmailAsync(string to, string resetLink);
        Task SendSupportNotificationEmailAsync(string to, string tenantName, string subject, string messagePreview, string conversationType);
    }
}
