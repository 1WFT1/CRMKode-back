using Microsoft.EntityFrameworkCore;
using CRMKode.Models;
using CRMKode.Data;
using CRMKode.DTOs;

namespace CRMKode.Services
{
    public interface IAuditService
    {
        Task LogAsync(int userId, string actionType, int? objectId, ObjectType? objectType, string description, bool isSuccess = true, string? errorMessage = null);
        Task<List<AuditLog>> GetLogsAsync(AuditLogFilterDto filter);
        Task<int> GetLogsCountAsync(AuditLogFilterDto filter);
    }

    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditService(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(int userId, string actionType, int? objectId, ObjectType? objectType,
            string description, bool isSuccess = true, string? errorMessage = null)
        {
            var ipAddress = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            // Преобразуем строку в enum
            var actionTypeEnum = Enum.Parse<AuditActionType>(actionType);

            var auditLog = new AuditLog
            {
                CreatedAt = DateTime.UtcNow,
                UserId = userId,
                IpAddress = ipAddress,
                ActionType = actionTypeEnum,
                ObjectId = objectId,
                ObjectType = objectType,
                Description = description,
                IsSuccess = isSuccess,
                ErrorMessage = errorMessage
            };

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
        }

        public async Task<List<AuditLog>> GetLogsAsync(AuditLogFilterDto filter)
        {
            var query = _context.AuditLogs
                .Include(a => a.User)
                .AsQueryable();

            if (filter.DateFrom.HasValue)
                query = query.Where(a => a.CreatedAt >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(a => a.CreatedAt <= filter.DateTo.Value);

            if (filter.UserId.HasValue)
                query = query.Where(a => a.UserId == filter.UserId.Value);

            if (filter.ActionType.HasValue)
                query = query.Where(a => (int)a.ActionType == filter.ActionType.Value);

            if (filter.ObjectId.HasValue)
                query = query.Where(a => a.ObjectId == filter.ObjectId.Value);

            if (filter.ObjectType.HasValue)
                query = query.Where(a => a.ObjectType == (ObjectType?)filter.ObjectType.Value);

            return await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();
        }

        public async Task<int> GetLogsCountAsync(AuditLogFilterDto filter)
        {
            var query = _context.AuditLogs.AsQueryable();

            if (filter.DateFrom.HasValue)
                query = query.Where(a => a.CreatedAt >= filter.DateFrom.Value);

            if (filter.DateTo.HasValue)
                query = query.Where(a => a.CreatedAt <= filter.DateTo.Value);

            if (filter.UserId.HasValue)
                query = query.Where(a => a.UserId == filter.UserId.Value);

            if (filter.ActionType.HasValue)
                query = query.Where(a => (int)a.ActionType == filter.ActionType.Value);

            return await query.CountAsync();
        }
    }
}