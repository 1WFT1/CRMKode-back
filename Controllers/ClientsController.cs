using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMKode.Data;
using CRMKode.Models;
using CRMKode.DTOs;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ClientsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetClients()
        {
            var clients = await _context.Clients
                .Select(c => new ClientDto
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    Email = c.Email,
                    Phone = c.Phone,
                    Type = c.Type == ClientType.LegalEntity ? "LegalEntity" : "PhysicalEntity",
                    CreatedAt = c.CreatedAt,
                    Source = c.Source.ToString(),
                    Comment = c.Comment,
                    Inn = c.Inn,
                    Kpp = c.Kpp,
                    LegalAddress = c.LegalAddress,
                    ActualAddress = c.ActualAddress,
                    DealsCount = _context.Deals.Count(d => d.ClientId == c.Id)
                })
                .ToListAsync();

            return Ok(clients);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetClient(int id)
        {
            var client = await _context.Clients
                .Where(c => c.Id == id)
                .Select(c => new ClientDto
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    Email = c.Email,
                    Phone = c.Phone,
                    Type = c.Type == ClientType.LegalEntity ? "LegalEntity" : "PhysicalEntity",
                    CreatedAt = c.CreatedAt,
                    Source = c.Source.ToString(),
                    Comment = c.Comment,
                    Inn = c.Inn,
                    Kpp = c.Kpp,
                    LegalAddress = c.LegalAddress,
                    ActualAddress = c.ActualAddress,
                    DealsCount = _context.Deals.Count(d => d.ClientId == c.Id)
                })
                .FirstOrDefaultAsync();

            if (client == null)
                return NotFound();

            return Ok(client);
        }

        [HttpPost]
        public async Task<IActionResult> CreateClient([FromBody] CreateClientDto request)
        {
            var client = new Client
            {
                FullName = request.FullName,
                Email = request.Email,
                Phone = request.Phone,
                Type = (ClientType)request.Type,
                Inn = request.Inn,
                Kpp = request.Kpp,
                LegalAddress = request.LegalAddress,
                ActualAddress = request.ActualAddress,
                Comment = request.Comment,
                Source = ClientSource.Manual,
                CreatedAt = DateTime.UtcNow
            };

            _context.Clients.Add(client);
            await _context.SaveChangesAsync();

            return Ok(new ClientDto
            {
                Id = client.Id,
                FullName = client.FullName,
                CreatedAt = client.CreatedAt,
                Source = client.Source.ToString(),
                DealsCount = 0
            });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateClient(int id, [FromBody] UpdateClientDto request)
        {
            try
            {
                Console.WriteLine($"UpdateClient {id} called");
                Console.WriteLine($"Data: FullName={request.FullName}, Type={request.Type}, Inn={request.Inn}");

                var client = await _context.Clients.FindAsync(id);
                if (client == null)
                {
                    Console.WriteLine($"Client {id} not found");
                    return NotFound(new { message = "Клиент не найден" });
                }

                Console.WriteLine($"Client found: {client.FullName}");

                // Обновляем поля с проверкой на null
                client.FullName = request.FullName ?? client.FullName;
                client.Email = request.Email ?? client.Email;
                client.Phone = request.Phone ?? client.Phone;
                client.Type = (ClientType)request.Type;
                client.Inn = request.Inn ?? client.Inn;
                client.Kpp = request.Kpp ?? client.Kpp;
                client.LegalAddress = request.LegalAddress ?? client.LegalAddress;
                client.ActualAddress = request.ActualAddress ?? client.ActualAddress;
                client.Comment = request.Comment ?? client.Comment;

                await _context.SaveChangesAsync();
                Console.WriteLine($"Client {id} updated successfully");

                return Ok(new { message = "Клиент обновлён" });
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"DB Error: {ex.InnerException?.Message ?? ex.Message}");
                return StatusCode(500, new { message = $"Ошибка базы данных: {ex.InnerException?.Message ?? ex.Message}" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return StatusCode(500, new { message = $"Ошибка: {ex.Message}" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteClient(int id)
        {
            var client = await _context.Clients
                .Include(c => c.Deals)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (client == null)
                return NotFound();

            if (client.Deals.Any())
            {
                return BadRequest(new { message = "Нельзя удалить клиента, так как у него есть связанные сделки" });
            }

            _context.Clients.Remove(client);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Клиент удалён" });
        }
    }
}