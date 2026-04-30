using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using MimeKit.Text;
using TT.Application.Services;
using TT.InnerInfrastructure.Templates;

namespace TT.InnerInfrastructure.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var emailSettings = _configuration.GetSection("EmailSettings");
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(emailSettings["SenderName"], emailSettings["SenderEmail"]));
                message.To.Add(new MailboxAddress("", to));
                message.Subject = subject;

                var htmlPart = new TextPart(TextFormat.Html)
                {
                    Text = body,
                    ContentType = { Charset = "utf-8" }
                };
                message.Body = htmlPart;

                using var client = new SmtpClient();
                
                // Security: Only bypass certificate validation in Development or if explicitly allowed via Env Var.
                // Hostinger's smtp.your-provider.com has a valid CA-signed certificate, so bypass is NOT required in Production.
                var allowInsecure = _configuration["EmailSettings:AllowInsecureSmtp"] == "true" || Environment.GetEnvironmentVariable("ALLOW_INSECURE_SMTP") == "true";
                
                if (allowInsecure)
                {
                    client.ServerCertificateValidationCallback = (s, c, h, e) => true;
                }

                // For Port 465 use UseSsl = true (SslOnConnect), for 587 use StartTls
                var port = int.Parse(emailSettings["SmtpPort"]);
                var secureSocketOptions = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

                await client.ConnectAsync(emailSettings["SmtpServer"], port, secureSocketOptions);
                await client.AuthenticateAsync(emailSettings["SenderEmail"], emailSettings["SmtpPassword"]);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Email sent successfully to {To} via {Server}", to, emailSettings["SmtpServer"]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending email to {To}", to);
                throw;
            }
        }

        public async Task SendActivationEmailAsync(string to, string confirmationLink)
        {
            var body = EmailTemplates.ActivationEmail(confirmationLink);
            await SendEmailAsync(to, "Hesap Aktivasyonu - TelefonHub", body);
        }

        public async Task SendPasswordResetEmailAsync(string to, string resetLink)
        {
            var body = EmailTemplates.PasswordResetEmail(resetLink);
            await SendEmailAsync(to, "\u015Eifre S\u0131f\u0131rlama Talebi - TelefonHub", body);
        }

        public async Task SendSupportNotificationEmailAsync(string to, string tenantName, string subject, string messagePreview, string conversationType)
        {
            var body = EmailTemplates.SupportNotificationEmail(tenantName, subject, messagePreview, conversationType);
            await SendEmailAsync(to, $"{conversationType}: {subject}", body);
        }
    }
}
