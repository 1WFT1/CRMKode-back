using CRMKode.Data;
using CRMKode.Models;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace CRMKode.Services
{
    public class EmailParserService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<EmailParserService> _logger;        
        private readonly IConfiguration _configuration;

        // Кэшированные настройки фильтрации
        private string[] _blockedLocalParts;
        private string[] _blockedEmails;
        private string[] _blockedSubjects;

        public EmailParserService(
            IServiceScopeFactory scopeFactory,
            ILogger<EmailParserService> logger,
            IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;

            // Загружаем настройки фильтрации из конфигурации
            _blockedLocalParts = _configuration.GetSection("EmailParser:BlockedLocalParts").Get<string[]>()
                ?? new[] { "mailer-daemon", "postmaster", "noreply", "no-reply", "donotreply" };
            _blockedEmails = _configuration.GetSection("EmailParser:BlockedEmails").Get<string[]>()
                ?? new[] { "mailer-daemon@yandex.ru", "postmaster@yandex.ru", "noreply@yandex.ru", "no-reply@yandex.ru" };
            _blockedSubjects = _configuration.GetSection("EmailParser:BlockedSubjects").Get<string[]>()
                ?? new[] { "недоставлен", "undelivered", "failure", "delivery status" };
        }

        private bool IsBlockedEmail(string fromEmail, string subject)
        {
            if (string.IsNullOrEmpty(fromEmail))
                return true;

            // Проверка по полному email
            if (_blockedEmails.Contains(fromEmail))
                return true;

            // Проверка по локальной части (до @)
            var localPart = fromEmail.Split('@')[0].ToLower();
            if (_blockedLocalParts.Contains(localPart))
                return true;

            // Проверка по теме письма
            if (!string.IsNullOrEmpty(subject))
            {
                var subjectLower = subject.ToLower();
                if (_blockedSubjects.Any(s => subjectLower.Contains(s)))
                    return true;
            }

            return false;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ParseEmailsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in email parsing cycle");
                }

                // Ждём 5 минут
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }

        private async Task ParseEmailsAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var encryptionService = scope.ServiceProvider.GetRequiredService<IEncryptionService>();

            var settings = await context.EmailSettings.FirstOrDefaultAsync();
            if (settings == null || string.IsNullOrEmpty(settings.ImapServer))
            {
                _logger.LogDebug("Email settings not configured, skipping parsing");
                return;
            }

            // Дешифруем пароль
            string decryptedPassword = encryptionService.Decrypt(settings.Password);

            if (string.IsNullOrEmpty(decryptedPassword))
            {
                _logger.LogWarning("Decrypted password is empty for email {Email}", settings.Email);
                return;
            }

            try
            {
                using var client = new ImapClient();
                await client.ConnectAsync(settings.ImapServer, settings.ImapPort, SecureSocketOptions.SslOnConnect);
                await client.AuthenticateAsync(settings.Email, decryptedPassword);

                var inbox = client.Inbox;
                await inbox.OpenAsync(FolderAccess.ReadWrite);

                var query = SearchQuery.NotSeen.And(SearchQuery.SentSince(DateTime.UtcNow.AddDays(-7)));
                var uids = await inbox.SearchAsync(query);

                _logger.LogInformation("Found {Count} unprocessed emails", uids.Count);

                foreach (var uid in uids)
                {
                    try
                    {
                        var message = await inbox.GetMessageAsync(uid);
                        await ProcessMessageAsync(context, message);  // ← ТОЛЬКО 2 аргумента
                        await inbox.AddFlagsAsync(uid, MessageFlags.Seen, true);
                        _logger.LogInformation("Processed email {Uid}", uid);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing email {Uid}", uid);
                    }
                }

                await client.DisconnectAsync(true);
                _logger.LogInformation("Email parsing cycle completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "IMAP error for {Email}", settings.Email);
            }
        }

        private async Task ProcessMessageAsync(ApplicationDbContext context, MimeMessage message)
        {
            var messageId = message.MessageId;

            // Проверяем дубликат
            if (await context.EmailMessages.AnyAsync(e => e.MessageId == messageId))
                return;

            var fromEmail = message.From.Mailboxes.FirstOrDefault()?.Address;
            if (string.IsNullOrEmpty(fromEmail))
                return;

            if (IsBlockedEmail(fromEmail, message.Subject))
            {
                _logger.LogInformation("Skipping blocked email from: {FromEmail}, subject: {Subject}", fromEmail, message.Subject);
                return;
            }


            // Ищем клиента
            var client = await context.Clients.FirstOrDefaultAsync(c => c.Email == fromEmail);

            if (client == null)
            {
                client = new Client
                {
                    FullName = fromEmail.Split('@')[0],
                    Email = fromEmail,
                    Type = ClientType.PhysicalEntity,
                    Source = ClientSource.FromEmail,
                    CreatedAt = DateTime.UtcNow
                };
                context.Clients.Add(client);
                await context.SaveChangesAsync();
            }

            // Получаем настройки для распределения лидов
            var settings = await context.EmailSettings.FirstOrDefaultAsync();

            // Определяем менеджера для сделки (передаём settings)
            var managerId = await GetManagerForLeadAsync(context, settings); // ← 2 аргумента

            // Создаём сделку
            var subject = string.IsNullOrEmpty(message.Subject) ? "Новое письмо" : message.Subject;
            var title = $"{client.FullName} - {subject[..Math.Min(50, subject.Length)]}";

            var deal = new Deal
            {
                DealNumber = await GenerateDealNumberAsync(context),
                Title = title,
                ClientId = client.Id,
                ManagerId = managerId,
                StatusId = 1,
                Source = DealSource.FromEmail,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            context.Deals.Add(deal);
            await context.SaveChangesAsync();

            // Сохраняем письмо
            var emailMessage = new EmailMessage
            {
                MessageId = messageId,
                DealId = deal.Id,
                ClientId = client.Id,
                Direction = EmailDirection.Incoming,
                FromAddress = fromEmail,
                ToAddress = message.To.ToString(),
                Subject = message.Subject,
                BodyPlainText = message.TextBody,
                BodyHtml = message.HtmlBody,
                SentAt = message.Date.UtcDateTime,
                ProcessingStatus = ProcessingStatus.AutoProcessed
            };
            context.EmailMessages.Add(emailMessage);
            await context.SaveChangesAsync();

            _logger.LogInformation($"Создана сделка {deal.DealNumber} из письма от {fromEmail}");
        }

        private async Task<int> GetManagerForLeadAsync(ApplicationDbContext context, EmailSettings settings)
        {
            var managers = await context.Users
                .Where(u => u.Role == UserRole.Manager && u.IsActive)
                .OrderBy(u => u.Id)
                .Select(u => u.Id)
                .ToListAsync();

            if (!managers.Any())
                return 0;

            // Проверяем тип распределения
            if (settings.LeadDistributionRule == 0) // Round-robin
            {
                var setting = await context.SystemSettings
                    .FirstOrDefaultAsync(s => s.Key == "LastAssignedManagerIndex");

                int lastIndex = -1;
                if (setting != null && int.TryParse(setting.Value, out int parsed))
                    lastIndex = parsed;

                var nextIndex = (lastIndex + 1) % managers.Count;
                var managerId = managers[nextIndex];

                if (setting == null)
                {
                    context.SystemSettings.Add(new SystemSetting
                    {
                        Key = "LastAssignedManagerIndex",
                        Value = nextIndex.ToString()
                    });
                }
                else
                {
                    setting.Value = nextIndex.ToString();
                }
                await context.SaveChangesAsync();

                return managerId;
            }
            else if (settings.LeadDistributionRule == 2) // Ручное
            {
                // Не назначаем менеджера
                return 0;
            }
            else // По домену или другой
            {
                return managers.FirstOrDefault();
            }
        }

        private async Task<string> GenerateDealNumberAsync(ApplicationDbContext context)
        {
            var year = DateTime.UtcNow.Year;
            var lastDeal = await context.Deals
                .Where(d => d.DealNumber.StartsWith($"КД-{year}-"))
                .OrderByDescending(d => d.DealNumber)
                .FirstOrDefaultAsync();

            int nextNumber = 1;
            if (lastDeal != null)
            {
                var parts = lastDeal.DealNumber.Split('-');
                if (parts.Length == 3 && int.TryParse(parts[2], out int lastNum))
                    nextNumber = lastNum + 1;
            }

            return $"КД-{year}-{nextNumber:D5}";
        }
    }
}