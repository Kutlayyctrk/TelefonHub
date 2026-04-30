using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class AdminAlertService : IAdminAlertService
    {
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminAlertService> _logger;

        private const string FallbackAdminEmail = "ktlyyctrk@gmail.com";

        public AdminAlertService(IEmailService emailService, IConfiguration configuration, ILogger<AdminAlertService> logger)
        {
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendAlertAsync(string subject, string eventTitle, string details)
        {
            string adminEmail = _configuration["AdminAlertEmail"] ?? FallbackAdminEmail;

            try
            {
                string body = BuildAlertEmail(eventTitle, details);
                await _emailService.SendEmailAsync(adminEmail, $"[TelefonHub] {subject}", body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send admin alert email. Subject={Subject}", subject);
            }
        }

        private static string BuildAlertEmail(string eventTitle, string details)
        {
            string timestamp = DateTime.UtcNow.AddHours(3).ToString("dd.MM.yyyy HH:mm");

            return $@"
<!DOCTYPE html>
<html lang=""tr"">
<head><meta charset=""utf-8""></head>
<body style=""margin:0;padding:0;background-color:#f0f0f5;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;"">
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f0f0f5;padding:30px 0;"">
<tr><td align=""center"">

    <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;"">
    <tr>
        <td align=""center"" style=""padding:20px 0 25px 0;"">
            <span style=""font-size:24px;font-weight:700;color:#1a1a2e;letter-spacing:-0.5px;"">
                &#128241; Telefon<span style=""color:#8b5cf6;"">Hub</span> Admin
            </span>
        </td>
    </tr>
    </table>

    <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.08);"">
    <tr>
        <td style=""background:linear-gradient(135deg,#1a1a2e 0%,#16213e 50%,#1a1a2e 100%);padding:30px 40px;text-align:center;"">
            <div style=""height:4px;background:linear-gradient(90deg,#8b5cf6,#a855f7,#c084fc,#a855f7,#8b5cf6);border-radius:2px;margin:-30px -40px 20px -40px;""></div>
            <div style=""font-size:32px;margin-bottom:12px;"">&#128276;</div>
            <h1 style=""margin:0 0 6px 0;font-size:22px;font-weight:700;color:#ffffff;"">{System.Net.WebUtility.HtmlEncode(eventTitle)}</h1>
            <p style=""margin:0;font-size:13px;color:#94a3b8;"">{timestamp} (TR)</p>
        </td>
    </tr>
    <tr>
        <td style=""background-color:#ffffff;padding:30px 40px;"">
            <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"">
            <tr>
                <td style=""padding:18px;background:rgba(139,92,246,.06);border-radius:10px;border-left:4px solid #8b5cf6;"">
                    <pre style=""margin:0;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;font-size:14px;color:#374151;line-height:1.7;white-space:pre-wrap;"">{System.Net.WebUtility.HtmlEncode(details)}</pre>
                </td>
            </tr>
            </table>
        </td>
    </tr>
    <tr>
        <td style=""background-color:#ffffff;padding:0 40px 30px 40px;border-top:1px solid #f0f0f5;"">
            <p style=""margin:0;padding-top:20px;font-size:12px;color:#94a3b8;text-align:center;"">Bu bildirim TelefonHub sistemi taraf&#305;ndan otomatik g&#246;nderilmi&#351;tir.</p>
        </td>
    </tr>
    </table>

</td></tr>
</table>
</body>
</html>";
        }
    }
}
