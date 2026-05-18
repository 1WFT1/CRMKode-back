using CRMKode.DTOs;
using CRMKode.Models;
using CRMKode.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly IFollowUpService _followUpService;
        private readonly IAuditService _auditService;

        public TasksController(IFollowUpService followUpService, IAuditService auditService)
        {
            _followUpService = followUpService;
            _auditService = auditService;
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyTasks()
        {
            var userId = GetCurrentUserId();
            var tasks = await _followUpService.GetUserTasksAsync(userId);

            var taskDtos = tasks.Select(t => new FollowUpTaskDto
            {
                Id = t.Id,
                DealId = t.DealId,
                DealTitle = t.Deal?.Title ?? "",
                ClientName = t.Deal?.Client?.FullName ?? "",
                ActionType = t.ActionType,
                Description = t.Description,
                DueDate = t.DueDate,
                Priority = t.Priority.ToString(),
                Status = t.Status.ToString(),
                CompletedAt = t.CompletedAt,
                CreatedAt = t.CreatedAt,
                AssignedToUserId = t.AssignedToUserId,
                AssignedToUserName = t.AssignedToUser != null ? $"{t.AssignedToUser.LastName} {t.AssignedToUser.FirstName}" : "",
                IsOverdue = t.Status == FollowUpTaskStatus.Overdue,
                DaysOverdue = t.Status == FollowUpTaskStatus.Overdue ? (int)(DateTime.UtcNow - t.DueDate).TotalDays : 0
            }).ToList();

            return Ok(taskDtos);
        }

        [HttpGet("deal/{dealId}")]
        public async Task<IActionResult> GetDealTasks(int dealId)
        {
            var tasks = await _followUpService.GetDealTasksAsync(dealId);

            var taskDtos = tasks.Select(t => new FollowUpTaskDto
            {
                Id = t.Id,
                DealId = t.DealId,
                ActionType = t.ActionType,
                Description = t.Description,
                DueDate = t.DueDate,
                Priority = t.Priority.ToString(),
                Status = t.Status.ToString(),
                CompletedAt = t.CompletedAt,
                CreatedAt = t.CreatedAt,
                AssignedToUserId = t.AssignedToUserId
            }).ToList();

            return Ok(taskDtos);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask([FromBody] CreateTaskDto dto)
        {
            var userId = GetCurrentUserId();

            var task = await _followUpService.CreateTaskAsync(dto, userId);

            return Ok(new { id = task.Id, message = "Задача успешно создана" });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] UpdateTaskDto dto)
        {
            var userId = GetCurrentUserId();

            try
            {
                Console.WriteLine($"=== UpdateTask вызван для ID: {id} ===");
                Console.WriteLine($"DTO: Description={dto.Description}, DueDate={dto.DueDate}, Priority={dto.Priority}");

                var task = await _followUpService.UpdateTaskAsync(id, dto, userId);
                if (task == null)
                    return NotFound(new { message = "Задача не найдена" });

                return Ok(new { message = "Задача обновлена", id = task.Id });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(403, new { message = ex.Message });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                return StatusCode(500, new { message = "Ошибка при обновлении задачи", error = ex.Message });
            }
        }


        [HttpPut("{id}/complete")]
        public async Task<IActionResult> CompleteTask(int id, [FromBody] CompleteTaskDto dto)
        {
            var userId = GetCurrentUserId();

            var task = await _followUpService.CompleteTaskAsync(id, dto, userId);
            if (task == null)
                return NotFound(new { message = "Задача не найдена" });

            return Ok(new
            {
                message = "Задача выполнена",
                taskId = task.Id,
                status = task.Status.ToString(),
                completedAt = task.CompletedAt
            });
        }
    }
}