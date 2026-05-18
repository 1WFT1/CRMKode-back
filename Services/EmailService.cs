using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;

namespace CRMKode.Services
{
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string to, string subject, string body);
        Task<bool> SendWelcomeEmailAsync(string to, string fullName, string temporaryPassword);
        Task<bool> SendPasswordResetEmailAsync(string to, string fullName, string newPassword);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<bool> SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var fromEmail = _configuration["EmailSettings:From"];
                var smtpServer = _configuration["EmailSettings:SmtpServer"];
                var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"]);
                var username = _configuration["EmailSettings:Username"];
                var password = _configuration["EmailSettings:Password"];

                // Проверка настроек
                if (string.IsNullOrEmpty(fromEmail))
                {
                    Console.WriteLine("Email error: From address is empty");
                    return false;
                }

                if (string.IsNullOrEmpty(smtpServer))
                {
                    Console.WriteLine("Email error: SMTP server is empty");
                    return false;
                }

                if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
                {
                    Console.WriteLine("Email error: Credentials are empty");
                    return false;
                }

                if (string.IsNullOrEmpty(to))
                {
                    Console.WriteLine("Email error: Recipient address is empty");
                    return false;
                }

                Console.WriteLine($"Attempting to send email from: {fromEmail}, to: {to}, via: {smtpServer}:{smtpPort}");

                var email = new MimeMessage();
                email.From.Add(new MailboxAddress("CRM КОДЭ", fromEmail));
                email.To.Add(new MailboxAddress("", to));
                email.Subject = subject;

                var builder = new BodyBuilder();
                builder.HtmlBody = body;
                email.Body = builder.ToMessageBody();

                using var smtp = new SmtpClient();

                // Добавляем таймаут
                smtp.Timeout = 10000;

                await smtp.ConnectAsync(smtpServer, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(username, password);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);

                Console.WriteLine($"Email sent successfully to {to}");
                return true;
            }
            catch (MailKit.Security.AuthenticationException ex)
            {
                Console.WriteLine($"Authentication error: {ex.Message}");
                Console.WriteLine("Possible solutions:");
                Console.WriteLine("1. For Yandex, use App Password (not regular password)");
                Console.WriteLine("2. Check your login (use full email)");
                Console.WriteLine("3. Enable IMAP in email settings");
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Email error: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> SendWelcomeEmailAsync(string to, string fullName, string temporaryPassword)
        {
            if (string.IsNullOrEmpty(to) || !to.Contains("@"))
            {
                Console.WriteLine($"Invalid recipient email: {to}");
                return false;
            }

            var subject = "Добро пожаловать в CRM КОДЭ";
            var body = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #1e4a6e;'>Добро пожаловать в CRM КОДЭ!</h2>
                    <p>Здравствуйте, <strong>{fullName}</strong>!</p>
                    <p>Ваша учётная запись создана в системе CRM КОДЭ.</p>
                    <div style='background: #f0f2f8; padding: 15px; border-radius: 8px; margin: 20px 0;'>
                        <p style='margin: 0 0 10px 0;'><strong>Ваши данные для входа:</strong></p>
                        <p style='margin: 5px 0;'>📧 <strong>Email:</strong> {to}</p>
                        <p style='margin: 5px 0;'>🔑 <strong>Временный пароль:</strong> {temporaryPassword}</p>
                    </div>
                    <p>⚠️ <strong>Важно:</strong> При первом входе рекомендуется сменить пароль.</p>
                    <a href='https://localhost:4200/login' style='display: inline-block; background: #1e4a6e; color: white; padding: 10px 20px; text-decoration: none; border-radius: 30px; margin-top: 15px;'>Войти в систему</a>
                    <hr style='margin: 20px 0; border: none; border-top: 1px solid #e2e8f0;'>
                    <p style='font-size: 12px; color: #64748b;'>© CRM КОДЭ. Система управления клиентами.</p>
                </div>";

            return await SendEmailAsync(to, subject, body);
        }

        public async Task<bool> SendPasswordResetEmailAsync(string to, string fullName, string newPassword)
        {
            if (string.IsNullOrEmpty(to) || !to.Contains("@"))
            {
                Console.WriteLine($"Invalid recipient email: {to}");
                return false;
            }

            var subject = "Сброс пароля в CRM КОДЭ";
            var body = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;'>
                    <h2 style='color: #1e4a6e;'>Сброс пароля</h2>
                    <p>Здравствуйте, <strong>{fullName}</strong>!</p>
                    <p>Ваш пароль был сброшен администратором.</p>
                    <div style='background: #f0f2f8; padding: 15px; border-radius: 8px; margin: 20px 0;'>
                        <p style='margin: 0 0 10px 0;'><strong>Новый пароль:</strong></p>
                        <p style='margin: 5px 0; font-size: 18px; font-family: monospace; background: white; padding: 10px; border-radius: 5px;'>{newPassword}</p>
                    </div>
                    <p>⚠️ <strong>Важно:</strong> После входа рекомендуется сменить пароль на свой.</p>
                    <a href='https://localhost:4200/login' style='display: inline-block; background: #1e4a6e; color: white; padding: 10px 20px; text-decoration: none; border-radius: 30px; margin-top: 15px;'>Войти в систему</a>
                    <hr style='margin: 20px 0; border: none; border-top: 1px solid #e2e8f0;'>
                    <p style='font-size: 12px; color: #64748b;'>© CRM КОДЭ. Система управления клиентами.</p>
                </div>";

            return await SendEmailAsync(to, subject, body);
        }
    }
}