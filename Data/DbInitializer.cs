using Microsoft.EntityFrameworkCore;
using CRMKode.Models;
using BCrypt.Net;

namespace CRMKode.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(ApplicationDbContext context)
        {
            // Добавляем статусы, если их нет
            if (!await context.Statuses.AnyAsync())
            {
                var statuses = new[]
                {
                    new Status { Name = "Новый лид", OrderNumber = 1, ColorHex = "#FF6B6B", MaxDays = 2, IsSystem = true },
                    new Status { Name = "В работе", OrderNumber = 2, ColorHex = "#4ECDC4", MaxDays = 7, IsSystem = true },
                    new Status { Name = "КП отправлено", OrderNumber = 3, ColorHex = "#45B7D1", MaxDays = 14, IsSystem = true },
                    new Status { Name = "Переговоры", OrderNumber = 4, ColorHex = "#96CEB4", MaxDays = 30, IsSystem = true },
                    new Status { Name = "Счёт выставлен", OrderNumber = 5, ColorHex = "#FFEAA7", MaxDays = 14, IsSystem = true },
                    new Status { Name = "Сделка закрыта (успех)", OrderNumber = 6, ColorHex = "#55EFC4", IsTerminal = true, IsSystem = true },
                    new Status { Name = "Сделка закрыта (проигрыш)", OrderNumber = 7, ColorHex = "#FF7675", IsTerminal = true, IsSystem = true },
                    new Status { Name = "Архив", OrderNumber = 8, ColorHex = "#B2BEC3", IsTerminal = true, IsSystem = true }
                };

                await context.Statuses.AddRangeAsync(statuses);
                await context.SaveChangesAsync();
            }

            // Добавляем администратора, если его нет
            if (!await context.Users.AnyAsync())
            {
                var admin = new User
                {
                    LastName = "Администратор",
                    FirstName = "Системы",
                    Email = "admin@kode.ru",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                    Role = UserRole.Admin,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                await context.Users.AddAsync(admin);
                await context.SaveChangesAsync();
            }
        }
    }
}