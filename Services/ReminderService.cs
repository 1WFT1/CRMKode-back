using Microsoft.EntityFrameworkCore;
using CRMKode.Data;

namespace CRMKode.Services
{
    public class ReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(IServiceScopeFactory scopeFactory, ILogger<ReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await CheckReminders();
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        private async Task CheckReminders()
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var now = DateTime.UtcNow;

            // Ищем встречи, которые начнутся через 15, 60 или 1440 минут
            var meetingsToRemind = await context.Meetings
                .Include(m => m.Organizer)
                .Include(m => m.Participants)
                .ThenInclude(p => p.User)
                .Where(m => m.StartTime > now && m.StartTime <= now.AddMinutes(15))
                .ToListAsync();

            foreach (var meeting in meetingsToRemind)
            {
                _logger.LogInformation($"📅 Напоминание: встреча '{meeting.Title}' в {meeting.StartTime}");
                // Здесь можно отправить email или push-уведомление
            }
        }
    }
}