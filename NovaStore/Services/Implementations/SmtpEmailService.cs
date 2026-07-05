using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using NovaStore.Services.Interfaces;
using NovaStore.Settings;

namespace NovaStore.Services.Implementations
{
    public class SmtpEmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<EmailSettings> settings, ILogger<SmtpEmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
                message.To.Add(MailboxAddress.Parse(to));
                message.Subject = subject;
                message.Body = new TextPart("html") { Text = body };

                using var client = new SmtpClient();
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_settings.SenderEmail, _settings.Password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send email to {To}", to);
            }
        }

        public async Task SendOrderConfirmationAsync(
            string customerEmail,
            string customerName,
            int orderId,
            decimal total)
        {
            var body = $@"
                <h2>NOVA Store</h2>
                <p>Hello {customerName},</p>
                <p>Your order has been placed successfully.</p>
                <p><strong>Order ID:</strong> {orderId}</p>
                <p><strong>Total:</strong> ${total:0.00}</p>
                <p>Thank you for shopping with us.</p>
            ";

            await SendAsync(customerEmail, $"Order #{orderId} Confirmation", body);
        }
    }
}