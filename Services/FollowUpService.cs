using Microsoft.EntityFrameworkCore;
using CRMKode.Models;
using CRMKode.Data;
using CRMKode.DTOs;

namespace CRMKode.Services
{
    public interface IFollowUpService
    {
        Task<FollowUpTask> CreateTaskAsync(CreateTaskDto dto, int currentUserId);
        Task<FollowUpTask?> UpdateTaskAsync(int taskId, UpdateTaskDto dto, int currentUserId);
        Task<FollowUpTask?> CompleteTaskAsync(int taskId, CompleteTaskDto dto, int currentUserId);
        Task<List<FollowUpTask>> GetUserTasksAsync(int userId);
        Task<List<FollowUpTask>> GetDealTasksAsync(int dealId);
        Task CheckOverdueTasksAsync();
        Task CreateAutoTaskAsync(int dealId, string description, DateTime dueDate, int createdByUserId, int assignedToUserId);
    }

    public class FollowUpService : IFollowUpService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;

        public FollowUpService(ApplicationDbContext context, IAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<FollowUpTask> CreateTaskAsync(CreateTaskDto dto, int currentUserId)
        {
            var deal = await _context.Deals.FindAsync(dto.DealId);
            if (deal == null)
                throw new Exception("Сделка не найдена");

            // Преобразуем строку в DateTime с указанием Kind = Utc
            DateTime dueDate;
            if (DateTime.TryParse(dto.DueDate, out dueDate))
            {
                dueDate = DateTime.SpecifyKind(dueDate, DateTimeKind.Utc);
            }
            else
            {
                dueDate = DateTime.UtcNow;
            }

            var task = new FollowUpTask
            {
                DealId = dto.DealId,
                ActionType = dto.ActionType,
                Description = dto.Description,
                DueDate = dueDate,
                Priority = (TaskPriority)dto.Priority,
                Status = FollowUpTaskStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = currentUserId,
                AssignedToUserId = dto.AssignedToUserId ?? deal.ManagerId
            };

            _context.FollowUpTasks.Add(task);
            await _context.SaveChangesAsync();

            await _auditService.LogAsync(currentUserId, "CreateTask", task.Id, ObjectType.Task,
                $"Создана задача: {dto.Description}");

            return task;
        }

        public async Task<FollowUpTask?> CompleteTaskAsync(int taskId, CompleteTaskDto dto, int currentUserId)
        {
            var task = await _context.FollowUpTasks
                .Include(t => t.Deal)
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (task == null)
                return null;

            // Просто отмечаем задачу как выполненную, игнорируя периодичность
            task.Status = FollowUpTaskStatus.Completed;
            task.CompletedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return task;
        }

        public async Task<List<FollowUpTask>> GetUserTasksAsync(int userId)
        {
            return await _context.FollowUpTasks
                .Include(t => t.Deal)
                    .ThenInclude(d => d.Client)
                .Include(t => t.AssignedToUser)
                .Where(t => t.AssignedToUserId == userId)
                .OrderBy(t => t.DueDate)
                .ToListAsync();
        }

        public async Task<List<FollowUpTask>> GetDealTasksAsync(int dealId)
        {
            return await _context.FollowUpTasks
                .Where(t => t.DealId == dealId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        public async Task CheckOverdueTasksAsync()
        {
            var overdueTasks = await _context.FollowUpTasks
                .Where(t => t.Status == FollowUpTaskStatus.Pending && t.DueDate < DateTime.UtcNow)
                .ToListAsync();

            foreach (var task in overdueTasks)
            {
                task.Status = FollowUpTaskStatus.Overdue;
            }

            if (overdueTasks.Any())
                await _context.SaveChangesAsync();
        }

        public async Task CreateAutoTaskAsync(int dealId, string description, DateTime dueDate, int createdByUserId, int assignedToUserId)
        {
            var task = new FollowUpTask
            {
                DealId = dealId,
                ActionType = "Автоматическая",
                Description = description,
                DueDate = dueDate,
                Priority = TaskPriority.High,
                Status = FollowUpTaskStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                CreatedByUserId = createdByUserId,
                AssignedToUserId = assignedToUserId
            };

            _context.FollowUpTasks.Add(task);
            await _context.SaveChangesAsync();
        }

        public async Task<FollowUpTask?> UpdateTaskAsync(int taskId, UpdateTaskDto dto, int currentUserId)
        {
            try
            {
                var task = await _context.FollowUpTasks.FindAsync(taskId);
                if (task == null)
                    return null;

                // Проверяем, что пользователь может редактировать задачу
                if (task.AssignedToUserId != currentUserId)
                    throw new UnauthorizedAccessException("Только исполнитель может редактировать задачу");

                Console.WriteLine($"=== Обновление задачи {taskId} ===");
                Console.WriteLine($"Старая дата: {task.DueDate}");
                Console.WriteLine($"Новая дата (строка): {dto.DueDate}");

                // Обновляем поля
                task.Description = dto.Description;

                // Парсим дату из строки (приходит в формате yyyy-MM-dd)
                if (!string.IsNullOrEmpty(dto.DueDate))
                {
                    if (DateTime.TryParse(dto.DueDate, out var dueDate))
                    {
                        // Создаём дату с UTC Kind
                        task.DueDate = new DateTime(dueDate.Year, dueDate.Month, dueDate.Day, 0, 0, 0, DateTimeKind.Utc);
                        Console.WriteLine($"Новая дата (UTC): {task.DueDate}");
                    }
                    else
                    {
                        task.DueDate = DateTime.UtcNow;
                        Console.WriteLine("Не удалось распарсить дату, установлена текущая");
                    }
                }
                else
                {
                    task.DueDate = DateTime.UtcNow;
                    Console.WriteLine("Дата пустая, установлена текущая");
                }

                task.Priority = (TaskPriority)dto.Priority;
                if (dto.AssignedToUserId.HasValue)
                    task.AssignedToUserId = dto.AssignedToUserId.Value;

                Console.WriteLine($"Сохраняем изменения...");
                await _context.SaveChangesAsync();
                Console.WriteLine($"Изменения сохранены");

                await _auditService.LogAsync(currentUserId, "UpdateTask", task.Id, ObjectType.Task,
                    $"Обновлена задача: {task.Description}");

                return task;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }
    }
}