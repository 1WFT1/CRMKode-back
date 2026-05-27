using Microsoft.EntityFrameworkCore;
using CRMKode.Models;
using CRMKode.Data;
using CRMKode.DTOs;

namespace CRMKode.Services
{
    public interface IDealService
    {
        Task<Deal?> GetDealByIdAsync(int id);
        Task<List<Deal>> GetDealsByUserAsync(int userId, string role);
        Task<Deal> CreateDealAsync(CreateDealDto dto, int currentUserId);
        Task<Deal?> UpdateDealAsync(int id, UpdateDealDto dto);
        Task<bool> ChangeStatusAsync(int id, ChangeDealStatusDto dto, int currentUserId);
        Task<bool> DeleteDealAsync(int id);
        Task<string> GenerateDealNumberAsync();
        Task<List<DealStatusHistory>> GetStatusHistoryAsync(int dealId);
    }

    public class DealService : IDealService
    {
        private readonly ApplicationDbContext _context;
        private readonly IFollowUpService _followUpService;
        private readonly IAuditService _auditService;

        public DealService(
            ApplicationDbContext context,
            IFollowUpService followUpService,
            IAuditService auditService)
        {
            _context = context;
            _followUpService = followUpService;
            _auditService = auditService;
        }

        public async Task<Deal?> GetDealByIdAsync(int id)
        {
            return await _context.Deals
                .Include(d => d.Client)
                .Include(d => d.Manager)
                .Include(d => d.Status)
                .Include(d => d.Meetings)
                .Include(d => d.FollowUpTasks)
                .Include(d => d.Documents)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<List<Deal>> GetDealsByUserAsync(int userId, string role)
        {
            var query = _context.Deals
                .Include(d => d.Client)
                .Include(d => d.Manager)
                .Include(d => d.Status)
                .AsQueryable();

            if (role == "Manager")
            {
                query = query.Where(d => d.ManagerId == userId);
            }
            // HeadOfSales видит все сделки отдела
            // Admin видит всё

            return await query
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();
        }

        public async Task<Deal> CreateDealAsync(CreateDealDto dto, int currentUserId)
        {
            var client = await _context.Clients.FindAsync(dto.ClientId);
            if (client == null)
                throw new Exception("Клиент не найден");

            var deal = new Deal
            {
                DealNumber = await GenerateDealNumberAsync(),
                Title = dto.Title,
                ClientId = dto.ClientId,
                ManagerId = dto.ManagerId ?? currentUserId,
                StatusId = 1, // "Новый лид"
                PlannedAmount = dto.PlannedAmount,
                Source = DealSource.Manual,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Comment = dto.Comment
            };

            _context.Deals.Add(deal);
            await _context.SaveChangesAsync();

            // Логируем создание
            await _auditService.LogAsync(currentUserId, "CreateDeal", deal.Id, ObjectType.Deal,
                $"Создана сделка {deal.DealNumber}");

            return deal;
        }

        public async Task<Deal?> UpdateDealAsync(int id, UpdateDealDto dto)
        {
            var deal = await _context.Deals.FindAsync(id);
            if (deal == null)
                return null;

            // Обновляем только те поля, которые были переданы
            if (!string.IsNullOrEmpty(dto.Title))
                deal.Title = dto.Title;

            if (dto.PlannedAmount.HasValue)
                deal.PlannedAmount = dto.PlannedAmount;

            if (dto.ManagerId.HasValue)
                deal.ManagerId = dto.ManagerId.Value;

            if (!string.IsNullOrEmpty(dto.Comment))
                deal.Comment = dto.Comment;

            if (dto.ActualAmount.HasValue)
                deal.ActualAmount = dto.ActualAmount;

            deal.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return deal;
        }

        public async Task<bool> ChangeStatusAsync(int id, ChangeDealStatusDto dto, int currentUserId)
        {
            var deal = await _context.Deals
                .Include(d => d.Status)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (deal == null)
                return false;

            var newStatus = await _context.Statuses.FindAsync(dto.NewStatusId);
            if (newStatus == null)
                return false;

            // Проверка допустимости перехода
            if (!IsTransitionValid(deal.StatusId, dto.NewStatusId))
                throw new InvalidOperationException("Недопустимый переход статуса");

            var oldStatusId = deal.StatusId;

            // Сохраняем историю
            var history = new DealStatusHistory
            {
                DealId = id,
                OldStatusId = oldStatusId,
                NewStatusId = dto.NewStatusId,
                ChangedByUserId = currentUserId,
                ChangedAt = DateTime.UtcNow,
                Comment = dto.Comment
            };
            _context.DealStatusHistories.Add(history);

            // Обновляем статус
            deal.StatusId = dto.NewStatusId;
            deal.UpdatedAt = DateTime.UtcNow;

            // Если сделка закрывается
            if (newStatus.IsTerminal)
            {
                deal.ClosedAt = DateTime.UtcNow;
                if (newStatus.Name == "Сделка закрыта (успех)" && dto.ActualAmount.HasValue)
                {
                    deal.ActualAmount = dto.ActualAmount;
                }
                else if (newStatus.Name == "Сделка закрыта (проигрыш)")
                {
                    deal.LossReason = dto.LossReason;
                }
            }

            await _context.SaveChangesAsync();

            // Автоматическое создание follow-up задач
            await CreateAutoFollowUpTasks(deal, newStatus, currentUserId);

            // Логируем изменение статуса
            await _auditService.LogAsync(currentUserId, "ChangeDealStatus", deal.Id, ObjectType.Deal,
                $"Изменён статус сделки {deal.DealNumber} с {oldStatusId} на {dto.NewStatusId}");

            return true;
        }

        private async Task CreateAutoFollowUpTasks(Deal deal, Status newStatus, int currentUserId)
        {
            if (newStatus.Name == "КП отправлено")
            {
                await _followUpService.CreateAutoTaskAsync(
                    deal.Id,
                    "Позвонить клиенту для получения обратной связи по КП",
                    DateTime.UtcNow.AddDays(3),
                    currentUserId,
                    deal.ManagerId);
            }
            else if (newStatus.Name == "Счёт выставлен")
            {
                await _followUpService.CreateAutoTaskAsync(
                    deal.Id,
                    "Проконтролировать оплату счёта",
                    DateTime.UtcNow.AddDays(7),
                    currentUserId,
                    deal.ManagerId);
            }
        }

        private bool IsTransitionValid(int oldStatusId, int newStatusId)
        {
            // Нельзя перейти в тот же статус
            if (oldStatusId == newStatusId)
                return false;

            // Администратор может всё, но здесь проверка для обычных пользователей
            var allowedTransitions = new Dictionary<int, List<int>>
            {
                { 1, new List<int> { 2, 7 } },  // Новый лид -> В работе, Проигрыш
                { 2, new List<int> { 3, 7 } },  // В работе -> КП отправлено, Проигрыш
                { 3, new List<int> { 4, 7 } },  // КП отправлено -> Переговоры, Проигрыш
                { 4, new List<int> { 5, 7, 6 } }, // Переговоры -> Счёт, Проигрыш, Успех
                { 5, new List<int> { 6, 7 } }    // Счёт выставлен -> Успех, Проигрыш
            };

            if (allowedTransitions.ContainsKey(oldStatusId))
                return allowedTransitions[oldStatusId].Contains(newStatusId);

            return false;
        }

        public async Task<bool> DeleteDealAsync(int id)
        {
            var deal = await _context.Deals.FindAsync(id);
            if (deal == null)
                return false;

            // Нельзя удалить активную сделку
            var status = await _context.Statuses.FindAsync(deal.StatusId);
            if (status != null && !status.IsTerminal)
                throw new InvalidOperationException("Нельзя удалить активную сделку. Сначала закройте её.");

            _context.Deals.Remove(deal);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<string> GenerateDealNumberAsync()
        {
            var year = DateTime.UtcNow.Year;
            var lastDeal = await _context.Deals
                .Where(d => d.DealNumber.StartsWith($"КД-{year}-"))
                .OrderByDescending(d => d.DealNumber)
                .FirstOrDefaultAsync();

            int nextNumber = 1;
            if (lastDeal != null)
            {
                var parts = lastDeal.DealNumber.Split('-');
                if (parts.Length == 3 && int.TryParse(parts[2], out int lastNum))
                {
                    nextNumber = lastNum + 1;
                }
            }

            return $"КД-{year}-{nextNumber:D5}";
        }

        public async Task<List<DealStatusHistory>> GetStatusHistoryAsync(int dealId)
        {
            return await _context.DealStatusHistories
                .Include(h => h.OldStatus)
                .Include(h => h.NewStatus)
                .Include(h => h.ChangedByUser)
                .Where(h => h.DealId == dealId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync();
        }
    }
}