using BCrypt.Net;
using CRMKode.Data;
using CRMKode.DTOs;
using CRMKode.Models;
using CRMKode.Services;
using MailKit.Net.Imap;
using MailKit.Security;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ========== ПОЛЬЗОВАТЕЛИ ==========
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _context.Users
                    .Select(u => new UserDto
                    {
                        Id = u.Id,
                        LastName = u.LastName,
                        FirstName = u.FirstName,
                        MiddleName = u.MiddleName,
                        Email = u.Email,
                        Role = u.Role.ToString(),
                        IsActive = u.IsActive,
                        CreatedAt = u.CreatedAt,
                        LastLoginAt = u.LastLoginAt,
                        DealsCount = _context.Deals.Count(d => d.ManagerId == u.Id)
                    })
                    .ToListAsync();

                return Ok(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            // Проверка на существующий email
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest(new { message = "Пользователь с таким email уже существует" });

            var user = new User
            {
                LastName = dto.LastName,
                FirstName = dto.FirstName,
                MiddleName = dto.MiddleName,
                Email = dto.Email,
                Role = (UserRole)dto.Role,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            // Генерируем временный пароль
            var temporaryPassword = GenerateRandomPassword();
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Отправляем email с паролем
            try
            {
                var emailService = HttpContext.RequestServices.GetRequiredService<IEmailService>();
                var fullName = $"{user.FirstName} {user.LastName}".Trim();
                await emailService.SendWelcomeEmailAsync(user.Email, fullName, temporaryPassword);
                Console.WriteLine($"Welcome email sent to {user.Email}");
                Console.WriteLine($"Password {temporaryPassword} - {user.PasswordHash}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send email: {ex.Message}");
            }

            return Ok(new { id = user.Id, message = "Пользователь создан. Пароль отправлен на email." });
        }


        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserDto dto)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound();

                user.LastName = dto.LastName;
                user.FirstName = dto.FirstName;
                user.MiddleName = dto.MiddleName;
                user.Role = (UserRole)dto.Role;
                user.IsActive = dto.IsActive;

                await _context.SaveChangesAsync();
                return Ok(new { message = "Пользователь обновлён" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user");
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("users/{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    return NotFound(new { message = "Пользователь не найден" });

                var newPassword = GenerateRandomPassword();
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                user.LastPasswordChangeAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Отправка email
                try
                {
                    var emailService = HttpContext.RequestServices.GetRequiredService<IEmailService>();
                    var fullName = $"{user.FirstName} {user.LastName}".Trim();
                    await emailService.SendPasswordResetEmailAsync(user.Email, fullName, newPassword);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to send email: {ex.Message}");
                }

                return Ok(new { message = "Пароль сброшен, новый пароль отправлен на email" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Reset password error: {ex.Message}");
                return StatusCode(500, new { message = "Ошибка при сбросе пароля" });
            }
        }

        private string GenerateRandomPassword()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        // ========== ЖУРНАЛ АУДИТА ==========
        [HttpGet("audit-logs")]
        public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? dateFrom = null,
        [FromQuery] string? dateTo = null,
        [FromQuery] int? userId = null,
        [FromQuery] int? actionType = null)
        {
            try
            {
                _logger.LogInformation($"GetAuditLogs called with page={page}, pageSize={pageSize}, dateFrom={dateFrom}, dateTo={dateTo}, userId={userId}, actionType={actionType}");

                var query = _context.AuditLogs
                    .Include(a => a.User)
                    .AsQueryable();

                // Преобразуем даты в UTC
                if (!string.IsNullOrEmpty(dateFrom) && DateTime.TryParse(dateFrom, out var fromDate))
                {
                    var fromDateUtc = DateTime.SpecifyKind(fromDate, DateTimeKind.Utc);
                    query = query.Where(a => a.CreatedAt >= fromDateUtc);
                }
                if (!string.IsNullOrEmpty(dateTo) && DateTime.TryParse(dateTo, out var toDate))
                {
                    var toDateUtc = DateTime.SpecifyKind(toDate, DateTimeKind.Utc).AddDays(1);
                    query = query.Where(a => a.CreatedAt <= toDateUtc);
                }
                if (userId.HasValue)
                    query = query.Where(a => a.UserId == userId.Value);
                if (actionType.HasValue)
                    query = query.Where(a => (int)a.ActionType == actionType.Value);

                var totalCount = await query.CountAsync();

                var logs = await query
                    .OrderByDescending(a => a.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(a => new AuditLogDto
                    {
                        Id = a.Id,
                        CreatedAt = a.CreatedAt,
                        UserId = a.UserId,
                        UserName = a.User == null ? "Unknown" : a.User.LastName + " " + a.User.FirstName,
                        UserEmail = a.User == null ? "" : a.User.Email,
                        IpAddress = a.IpAddress,
                        ActionType = a.ActionType.ToString(),
                        ObjectId = a.ObjectId,
                        ObjectType = a.ObjectType == null ? null : a.ObjectType.ToString(),
                        Description = a.Description,
                        IsSuccess = a.IsSuccess,
                        ErrorMessage = a.ErrorMessage
                    })
                    .ToListAsync();

                Response.Headers.Add("X-Total-Count", totalCount.ToString());
                return Ok(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAuditLogs");
                return StatusCode(500, new { message = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        [HttpGet("audit-logs/count")]
        public async Task<IActionResult> GetAuditLogsCount(
        [FromQuery] string? dateFrom = null,
        [FromQuery] string? dateTo = null,
        [FromQuery] int? userId = null,
        [FromQuery] int? actionType = null)
        {
            try
            {
                var query = _context.AuditLogs.AsQueryable();

                // Преобразуем даты в UTC
                if (!string.IsNullOrEmpty(dateFrom) && DateTime.TryParse(dateFrom, out var fromDate))
                {
                    var fromDateUtc = DateTime.SpecifyKind(fromDate, DateTimeKind.Utc);
                    query = query.Where(a => a.CreatedAt >= fromDateUtc);
                }
                if (!string.IsNullOrEmpty(dateTo) && DateTime.TryParse(dateTo, out var toDate))
                {
                    var toDateUtc = DateTime.SpecifyKind(toDate, DateTimeKind.Utc).AddDays(1);
                    query = query.Where(a => a.CreatedAt <= toDateUtc);
                }
                if (userId.HasValue)
                    query = query.Where(a => a.UserId == userId.Value);
                if (actionType.HasValue)
                    query = query.Where(a => (int)a.ActionType == actionType.Value);

                var count = await query.CountAsync();
                return Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAuditLogsCount");
                return Ok(0);
            }
        }

        // ========== НАСТРОЙКИ ПОЧТЫ ==========
        private static EmailSettingsDto _emailSettings = new EmailSettingsDto
        {
            ImapServer = "imap.yandex.ru",
            ImapPort = 993,
            SmtpServer = "smtp.yandex.ru",
            SmtpPort = 587,
            Email = "sales@kode.ru",
            Password = "",
            CheckIntervalMinutes = 5,
            LeadDistributionRule = 0
        };

        [HttpGet("email-settings")]
        public IActionResult GetEmailSettings()
        {
            var settings = new EmailSettingsDto
            {
                ImapServer = _emailSettings.ImapServer,
                ImapPort = _emailSettings.ImapPort,
                SmtpServer = _emailSettings.SmtpServer,
                SmtpPort = _emailSettings.SmtpPort,
                Email = _emailSettings.Email,
                CheckIntervalMinutes = _emailSettings.CheckIntervalMinutes,
                LeadDistributionRule = _emailSettings.LeadDistributionRule
            };
            return Ok(settings);
        }

        [HttpPut("email-settings")]
        public IActionResult UpdateEmailSettings([FromBody] EmailSettingsDto settings)
        {
            _emailSettings.ImapServer = settings.ImapServer;
            _emailSettings.ImapPort = settings.ImapPort;
            _emailSettings.SmtpServer = settings.SmtpServer;
            _emailSettings.SmtpPort = settings.SmtpPort;
            _emailSettings.Email = settings.Email;
            if (!string.IsNullOrEmpty(settings.Password))
                _emailSettings.Password = settings.Password;
            _emailSettings.CheckIntervalMinutes = settings.CheckIntervalMinutes;
            _emailSettings.LeadDistributionRule = settings.LeadDistributionRule;

            return Ok(new { message = "Настройки сохранены" });
        }

        [HttpPost("email-settings/test")]
        public async Task<IActionResult> TestEmailConnection([FromBody] TestEmailConnectionRequest request)
        {
            try
            {
                using var client = new ImapClient();
                await client.ConnectAsync(request.ImapServer, request.ImapPort, SecureSocketOptions.SslOnConnect);
                await client.AuthenticateAsync(request.Email, request.Password);
                await client.DisconnectAsync(true);

                return Ok(new { message = "Подключение успешно" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Ошибка подключения: {ex.Message}" });
            }
        }

        // ========== НЕРАЗОБРАННЫЕ ПИСЬМА ==========
        [HttpGet("unprocessed-emails")]
        public async Task<IActionResult> GetUnprocessedEmails()
        {
            try
            {
                var emails = await _context.EmailMessages
                    .Where(e => e.ProcessingStatus == ProcessingStatus.Pending || e.ProcessingStatus == ProcessingStatus.Error)
                    .OrderByDescending(e => e.SentAt)
                    .Select(e => new EmailMessageDto
                    {
                        Id = e.Id,
                        MessageId = e.MessageId,
                        DealId = e.DealId,
                        ClientId = e.ClientId,
                        ClientName = e.Client == null ? "" : e.Client.FullName,
                        Direction = e.Direction.ToString(),
                        FromAddress = e.FromAddress,
                        ToAddress = e.ToAddress,
                        Subject = e.Subject,
                        BodyPlainText = e.BodyPlainText,
                        SentAt = e.SentAt,
                        ProcessingStatus = e.ProcessingStatus.ToString()
                    })
                    .ToListAsync();

                return Ok(emails);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unprocessed emails");
                return StatusCode(500, new { message = ex.Message });
            }
        }



        public class TestEmailConnectionRequest
        {
            public string ImapServer { get; set; } = string.Empty;
            public int ImapPort { get; set; }
            public string Email { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        [HttpPost("emails/{id}/process")]
        public async Task<IActionResult> ProcessEmailManually(int id)
        {
            var email = await _context.EmailMessages.FindAsync(id);
            if (email == null)
                return NotFound();

            email.ProcessingStatus = ProcessingStatus.AutoProcessed;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Письмо обработано" });
        }

        [HttpDelete("emails/{id}")]
        public async Task<IActionResult> DeleteEmail(int id)
        {
            var email = await _context.EmailMessages.FindAsync(id);
            if (email == null)
                return NotFound();

            _context.EmailMessages.Remove(email);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Письмо удалено" });
        }

        [HttpGet("audit-actions/distinct")]
        public async Task<IActionResult> GetDistinctActionTypes()
        {
            var actionTypes = await _context.AuditLogs
                .Select(a => (int)a.ActionType)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            // Преобразуем число в название enum
            var result = actionTypes.Select(a => new {
                value = a,
                name = ((AuditActionType)a).ToString()
            }).ToList();

            return Ok(result);
        }

    }
}