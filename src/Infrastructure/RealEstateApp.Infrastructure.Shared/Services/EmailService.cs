using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RealEstateApp.Core.Application.Interfaces.Services;

namespace RealEstateApp.Infrastructure.Shared.Services
{
    public class EmailService : IEmailService
    {
        private const int MinTcpPort = 1;
        private const int MaxTcpPort = 65535;

        private readonly IConfiguration? _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration? configuration = null, ILogger<EmailService>? logger = null)
        {
            _configuration = configuration;
            _logger = logger ?? NullLogger<EmailService>.Instance;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var host = _configuration?["Smtp:Host"];
            var portStr = _configuration?["Smtp:Port"];
            var username = _configuration?["Smtp:Username"];
            var password = _configuration?["Smtp:Password"];
            var from = _configuration?["Smtp:From"];

            var smtpConfigured = !string.IsNullOrWhiteSpace(host)
                                 && !string.IsNullOrWhiteSpace(portStr)
                                 && !string.IsNullOrWhiteSpace(username)
                                 && !string.IsNullOrWhiteSpace(password)
                                 && !string.IsNullOrWhiteSpace(from);

            if (!smtpConfigured)
            {
                _logger.LogWarning("SMTP no configurado; envío de correo omitido. Asunto: {Subject}", subject);
                return;
            }

            if (!int.TryParse(portStr, out var port) || port < MinTcpPort || port > MaxTcpPort)
            {
                _logger.LogWarning("Puerto SMTP inválido ({Port}); envío de correo omitido. Asunto: {Subject}", portStr, subject);
                return;
            }

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(username, password),
                EnableSsl = true,
            };

            using var message = new MailMessage(from!, to, subject, body)
            {
                IsBodyHtml = true
            };
            await client.SendMailAsync(message);
        }
    }
}
