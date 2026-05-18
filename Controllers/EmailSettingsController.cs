using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MailKit.Net.Imap;
using MailKit.Security;
using CRMKode.Data;
using CRMKode.Models;
using CRMKode.DTOs;
using CRMKode.Services;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class EmailSettingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IEncryptionService _encryptionService;
        private readonly ILogger<EmailSettingsController> _logger;

        public EmailSettingsController(
            ApplicationDbContext context,
            IEncryptionService encryptionService,
            ILogger<EmailSettingsController> logger)
        {
            _context = context;
            _encryptionService = encryptionService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetSettings()
        {
            try
            {
                var settings = await _context.EmailSettings.FirstOrDefaultAsync();
                if (settings == null)
                {
                    settings = new EmailSettings
                    {
                        ImapServer = "",
                        ImapPort = 993,
                        SmtpServer = "",
                        SmtpPort = 587,
                        Email = "",
                        Password = "",
                        CheckIntervalMinutes = 5,
                        LeadDistributionRule = 0
                    };
                    _context.EmailSettings.Add(settings);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Created default EmailSettings record in database");
                }

                // НЕ возвращаем пароль клиенту
                return Ok(new
                {
                    settings.ImapServer,
                    settings.ImapPort,
                    settings.SmtpServer,
                    settings.SmtpPort,
                    settings.Email,
                    settings.CheckIntervalMinutes,
                    settings.LeadDistributionRule,
                    HasPassword = !string.IsNullOrEmpty(settings.Password)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting email settings");
                return StatusCode(500, new { message = "Ошибка получения настроек" });
            }
        }

        [HttpPut]
        public async Task<IActionResult> UpdateSettings([FromBody] EmailSettingsDto dto)
        {
            try
            {
                _logger.LogInformation("UpdateSettings called for email: {Email}", dto.Email);

                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Неверные данные", errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                var settings = await _context.EmailSettings.FirstOrDefaultAsync();
                if (settings == null)
                {
                    _logger.LogInformation("No settings found, creating new...");
                    settings = new EmailSettings();
                    _context.EmailSettings.Add(settings);
                }

                settings.ImapServer = dto.ImapServer;
                settings.ImapPort = dto.ImapPort;
                settings.SmtpServer = dto.SmtpServer;
                settings.SmtpPort = dto.SmtpPort;
                settings.Email = dto.Email;
                settings.CheckIntervalMinutes = dto.CheckIntervalMinutes;
                settings.LeadDistributionRule = dto.LeadDistributionRule;

                // Шифруем пароль только если он передан
                if (!string.IsNullOrEmpty(dto.Password))
                {
                    settings.Password = _encryptionService.Encrypt(dto.Password);
                    _logger.LogInformation("Password encrypted and saved");
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation("Settings saved successfully for Id={Id}", settings.Id);

                return Ok(new { message = "Настройки сохранены" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving email settings");
                return StatusCode(500, new { message = "Ошибка сохранения настроек" });
            }
        }

        [HttpPost("test")]
        public async Task<IActionResult> TestConnection([FromBody] EmailSettingsDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Неверные данные" });
                }

                _logger.LogInformation("Testing connection for email: {Email}", dto.Email);

                using var client = new ImapClient();
                await client.ConnectAsync(dto.ImapServer, dto.ImapPort, SecureSocketOptions.SslOnConnect);
                await client.AuthenticateAsync(dto.Email, dto.Password);
                await client.DisconnectAsync(true);

                _logger.LogInformation("Connection test successful for {Email}", dto.Email);
                return Ok(new { message = "Подключение успешно" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Connection test failed for {Email}", dto.Email);
                return BadRequest(new { message = "Ошибка подключения. Проверьте настройки." });
            }
        }

        [HttpGet("unprocessed")]
        public async Task<IActionResult> GetUnprocessedEmails([FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            try
            {
                var query = _context.EmailMessages
                    .Where(e => e.ProcessingStatus == ProcessingStatus.Pending ||
                               e.ProcessingStatus == ProcessingStatus.Error);

                var totalCount = await query.CountAsync();

                var emails = await query
                    .OrderByDescending(e => e.SentAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(e => new
                    {
                        e.Id,
                        e.MessageId,
                        e.FromAddress,
                        e.Subject,
                        e.BodyPlainText,
                        e.SentAt,
                        e.ProcessingStatus
                    })
                    .ToListAsync();

                Response.Headers.Add("X-Total-Count", totalCount.ToString());
                return Ok(emails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unprocessed emails");
                return StatusCode(500, new { message = "Ошибка получения писем" });
            }
        }

        [HttpPost("emails/{id}/process")]
        public async Task<IActionResult> ProcessEmail(int id)
        {
            try
            {
                var email = await _context.EmailMessages.FindAsync(id);
                if (email == null)
                    return NotFound(new { message = "Письмо не найдено" });

                email.ProcessingStatus = ProcessingStatus.AutoProcessed;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Email {Id} processed manually", id);
                return Ok(new { message = "Письмо обработано" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing email {Id}", id);
                return StatusCode(500, new { message = "Ошибка обработки письма" });
            }
        }

        [HttpDelete("emails/{id}")]
        public async Task<IActionResult> DeleteEmail(int id)
        {
            try
            {
                var email = await _context.EmailMessages.FindAsync(id);
                if (email == null)
                    return NotFound(new { message = "Письмо не найдено" });

                _context.EmailMessages.Remove(email);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Email {Id} deleted", id);
                return Ok(new { message = "Письмо удалено" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting email {Id}", id);
                return StatusCode(500, new { message = "Ошибка удаления письма" });
            }
        }
    }
}