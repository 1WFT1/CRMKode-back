using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CRMKode.DTOs;
using CRMKode.Services;
using System.Security.Claims;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DealsController : ControllerBase
    {
        private readonly IDealService _dealService;
        private readonly IAuditService _auditService;

        public DealsController(IDealService dealService, IAuditService auditService)
        {
            _dealService = dealService;
            _auditService = auditService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        private string GetCurrentUserRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? "Manager";
        }

        [HttpGet]
        public async Task<IActionResult> GetDeals()
        {
            var userId = GetCurrentUserId();
            var role = GetCurrentUserRole();

            var deals = await _dealService.GetDealsByUserAsync(userId, role);

            var dealDtos = deals.Select(d => new DealDto
            {
                Id = d.Id,
                DealNumber = d.DealNumber,
                Title = d.Title,
                ClientId = d.ClientId,
                ClientName = d.Client?.FullName ?? "",
                ManagerId = d.ManagerId,
                ManagerName = d.Manager != null ? $"{d.Manager.LastName} {d.Manager.FirstName}" : "",
                StatusId = d.StatusId,
                StatusName = d.Status?.Name ?? "",
                StatusColor = d.Status?.ColorHex ?? "#808080",
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt,
                PlannedAmount = d.PlannedAmount,
                ActualAmount = d.ActualAmount,
                Currency = d.Currency,
                Source = d.Source.ToString(),
                ClosedAt = d.ClosedAt,
                LossReason = d.LossReason,
                DaysInCurrentStatus = (int)(DateTime.UtcNow - d.UpdatedAt).TotalDays
            }).ToList();

            return Ok(dealDtos);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDeal(int id)
        {
            var deal = await _dealService.GetDealByIdAsync(id);
            if (deal == null)
                return NotFound(new { message = "Сделка не найдена" });

            var userId = GetCurrentUserId();
            var role = GetCurrentUserRole();

            // Проверка прав доступа
            if (role == "Manager" && deal.ManagerId != userId)
                return Forbid();

            var dealDto = new DealDto
            {
                Id = deal.Id,
                DealNumber = deal.DealNumber,
                Title = deal.Title,
                ClientId = deal.ClientId,
                ClientName = deal.Client?.FullName ?? "",
                ManagerId = deal.ManagerId,
                ManagerName = deal.Manager != null ? $"{deal.Manager.LastName} {deal.Manager.FirstName}" : "",
                StatusId = deal.StatusId,
                StatusName = deal.Status?.Name ?? "",
                StatusColor = deal.Status?.ColorHex ?? "#808080",
                CreatedAt = deal.CreatedAt,
                UpdatedAt = deal.UpdatedAt,
                PlannedAmount = deal.PlannedAmount,
                ActualAmount = deal.ActualAmount,
                Currency = deal.Currency,
                Source = deal.Source.ToString(),
                ClosedAt = deal.ClosedAt,
                LossReason = deal.LossReason,
                Comment = deal.Comment,
                DaysInCurrentStatus = (int)(DateTime.UtcNow - deal.UpdatedAt).TotalDays
            };

            return Ok(dealDto);
        }

        [HttpPost]
        public async Task<IActionResult> CreateDeal([FromBody] CreateDealDto dto)
        {
            var userId = GetCurrentUserId();

            var deal = await _dealService.CreateDealAsync(dto, userId);

            return Ok(new { id = deal.Id, dealNumber = deal.DealNumber, message = "Сделка успешно создана" });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDeal(int id, [FromBody] UpdateDealDto dto)
        {
            var deal = await _dealService.UpdateDealAsync(id, dto);
            if (deal == null)
                return NotFound(new { message = "Сделка не найдена" });

            return Ok(new { message = "Сделка успешно обновлена" });
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> ChangeStatus(int id, [FromBody] ChangeDealStatusDto dto)
        {
            var userId = GetCurrentUserId();

            try
            {
                var result = await _dealService.ChangeStatusAsync(id, dto, userId);
                if (!result)
                    return BadRequest(new { message = "Не удалось изменить статус" });

                return Ok(new { message = "Статус успешно изменён" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,HeadOfSales")]
        public async Task<IActionResult> DeleteDeal(int id)
        {
            try
            {
                var result = await _dealService.DeleteDealAsync(id);
                if (!result)
                    return NotFound(new { message = "Сделка не найдена" });

                return Ok(new { message = "Сделка успешно удалена" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetStatusHistory(int id)
        {
            var history = await _dealService.GetStatusHistoryAsync(id);

            var historyDtos = history.Select(h => new DealStatusHistoryDto
            {
                Id = h.Id,
                DealId = h.DealId,
                OldStatusName = h.OldStatus?.Name,
                NewStatusName = h.NewStatus?.Name ?? "",
                ChangedByUserName = h.ChangedByUser != null ? $"{h.ChangedByUser.LastName} {h.ChangedByUser.FirstName}" : "",
                ChangedAt = h.ChangedAt,
                Comment = h.Comment
            }).ToList();

            return Ok(historyDtos);
        }
    }
}