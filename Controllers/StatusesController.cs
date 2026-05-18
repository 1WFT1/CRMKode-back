using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMKode.Data;
using CRMKode.Models;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,HeadOfSales")]  // Добавили HeadOfSales
    public class StatusesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StatusesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]  // GET запросы доступны всем авторизованным
        public async Task<IActionResult> GetStatuses()
        {
            var statuses = await _context.Statuses
                .OrderBy(s => s.OrderNumber)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.OrderNumber,
                    s.ColorHex,
                    s.MaxDays,
                    s.IsTerminal,
                    s.IsSystem
                })
                .ToListAsync();

            return Ok(statuses);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStatus(int id)
        {
            var status = await _context.Statuses.FindAsync(id);
            if (status == null)
                return NotFound();

            return Ok(status);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,HeadOfSales")]  // Только Admin может создавать
        public async Task<IActionResult> CreateStatus([FromBody] CreateStatusRequest request)
        {
            var status = new Status
            {
                Name = request.Name,
                OrderNumber = request.OrderNumber,
                ColorHex = request.ColorHex,
                MaxDays = request.MaxDays,
                IsTerminal = request.IsTerminal,
                IsSystem = false
            };

            _context.Statuses.Add(status);
            await _context.SaveChangesAsync();

            return Ok(new { id = status.Id, message = "Статус создан" });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,HeadOfSales")]  // Только Admin может изменять
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var status = await _context.Statuses.FindAsync(id);
            if (status == null)
                return NotFound();

            if (status.IsSystem)
                return BadRequest(new { message = "Системный статус нельзя изменить" });

            status.Name = request.Name;
            status.OrderNumber = request.OrderNumber;
            status.ColorHex = request.ColorHex;
            status.MaxDays = request.MaxDays;
            status.IsTerminal = request.IsTerminal;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Статус обновлён" });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,HeadOfSales")]  
        public async Task<IActionResult> DeleteStatus(int id)
        {
            var status = await _context.Statuses.FindAsync(id);
            if (status == null)
                return NotFound();

            if (status.IsSystem)
                return BadRequest(new { message = "Системный статус нельзя удалить" });

            var hasDeals = await _context.Deals.AnyAsync(d => d.StatusId == id);
            if (hasDeals)
                return BadRequest(new { message = "Нельзя удалить статус, так как есть сделки с этим статусом" });

            _context.Statuses.Remove(status);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Статус удалён" });
        }
    }

    public class CreateStatusRequest
    {
        public string Name { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public string ColorHex { get; set; } = "#808080";
        public int? MaxDays { get; set; }
        public bool IsTerminal { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string Name { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public string ColorHex { get; set; } = "#808080";
        public int? MaxDays { get; set; }
        public bool IsTerminal { get; set; }
    }
}