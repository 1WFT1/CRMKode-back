using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMKode.Data;
using CRMKode.Models;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await _context.Users
                .Where(u => u.IsActive)
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.LastName,
                    u.FirstName,
                    u.MiddleName,
                    FullName = u.LastName + " " + u.FirstName,
                    u.Role
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _context.Users
                .Where(u => u.Id == id && u.IsActive)
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.LastName,
                    u.FirstName,
                    u.MiddleName,
                    FullName = u.LastName + " " + u.FirstName,
                    u.Role
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            return Ok(user);
        }

        [HttpGet("managers")]
        public async Task<IActionResult> GetManagers()
        {
            var managers = await _context.Users
                .Where(u => u.Role == UserRole.Manager && u.IsActive)
                .Select(u => new
                {
                    u.Id,
                    Name = u.LastName + " " + u.FirstName,
                    u.Email
                })
                .OrderBy(u => u.Name)
                .ToListAsync();

            return Ok(managers);
        }


    }
}