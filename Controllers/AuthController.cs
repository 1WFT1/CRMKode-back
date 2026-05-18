using CRMKode.Data;
using CRMKode.DTOs;
using CRMKode.Helpers;
using CRMKode.Models;
using CRMKode.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


using Microsoft.EntityFrameworkCore;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly JwtHelper _jwtHelper;
        private readonly IAuditService _auditService;
        private readonly ILogger<AuthController> _logger;
        private readonly IEncryptionService _encryptionService;

        public AuthController(
            IAuthService authService,
            JwtHelper jwtHelper,
            IAuditService auditService,
            IEncryptionService encryptionService,
            ILogger<AuthController> logger,
            ApplicationDbContext applicationDbContext)
        {
            _authService = authService;
            _jwtHelper = jwtHelper;
            _auditService = auditService;
            _logger = logger;
            _encryptionService = encryptionService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            try
            {
                // Расшифровываем пароль, если он пришел зашифрованным
                string decryptedPassword = dto.Password;

                // Пробуем расшифровать (если пароль не зашифрован, просто оставляем как есть)
                try
                {
                    decryptedPassword = _encryptionService.Decrypt(dto.Password);
                }
                catch
                {
                    // Если не получилось расшифровать, значит пароль не зашифрован
                    decryptedPassword = dto.Password;
                }

                var user = await _authService.AuthenticateAsync(dto.Email, decryptedPassword);

                if (user == null)
                    return Unauthorized(new { message = "Неверный email или пароль" });

                var token = _jwtHelper.GenerateToken(user);

                return Ok(new AuthResponseDto
                {
                    Id = user.Id,
                    Email = user.Email,
                    FullName = $"{user.LastName} {user.FirstName}",
                    Role = user.Role.ToString(),
                    Token = token,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(1440)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                return StatusCode(500, new { message = "Внутренняя ошибка сервера" });
            }
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
                await _auditService.LogAsync(userId, "Logout", null, null, "Выход из системы");

                _logger.LogInformation("User {UserId} logged out", userId);
                return Ok(new { message = "Выход выполнен успешно" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Logout error");
                return StatusCode(500, new { message = "Внутренняя ошибка сервера" });
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Неверные данные" });
                }

                var existingUser = await _authService.GetUserByEmailAsync(dto.Email);
                if (existingUser != null)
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

                await _authService.CreateUserAsync(user, dto.Password);

                var currentUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
                await _auditService.LogAsync(currentUserId, "CreateUser", user.Id, ObjectType.User,
                    $"Создан пользователь {user.Email}");

                return Ok(new { message = "Пользователь успешно создан" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Register error for email: {Email}", dto.Email);
                return StatusCode(500, new { message = "Внутренняя ошибка сервера" });
            }
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new { message = "Неверные данные" });
                }

                var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");

                var result = await _authService.ChangePasswordAsync(userId, dto.CurrentPassword, dto.NewPassword);

                if (!result)
                    return BadRequest(new { message = "Неверный текущий пароль" });

                await _auditService.LogAsync(userId, "ChangePassword", null, null, "Пароль изменён");

                _logger.LogInformation("Password changed for user {UserId}", userId);
                return Ok(new { message = "Пароль успешно изменён" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Change password error");
                return StatusCode(500, new { message = "Внутренняя ошибка сервера" });
            }
        }

    }
}