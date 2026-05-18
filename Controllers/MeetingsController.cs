using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMKode.Data;
using CRMKode.Models;
using CRMKode.DTOs;
using System.Security.Claims;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MeetingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MeetingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyMeetings()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var meetings = await _context.Meetings
                .Include(m => m.Deal)
                    .ThenInclude(d => d.Client)
                .Include(m => m.Organizer)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .Where(m => m.OrganizerId == userId || m.Participants.Any(p => p.UserId == userId))
                .OrderBy(m => m.StartTime)
                .ToListAsync();

            var result = meetings.Select(m => new MeetingDto
            {
                Id = m.Id,
                DealId = m.DealId,
                DealTitle = m.Deal?.Title ?? "",
                ClientName = m.Deal?.Client?.FullName ?? "",
                Title = m.Title,
                Type = m.Type.ToString(),
                StartTime = m.StartTime,
                EndTime = m.EndTime,
                Location = m.Location,
                VideoLink = m.VideoLink,
                Status = m.Status.ToString(),
                Outcome = m.Outcome,
                Comment = m.Comment,
                OrganizerId = m.OrganizerId,
                OrganizerName = m.Organizer != null ? $"{m.Organizer.LastName} {m.Organizer.FirstName}" : "",
                ReminderMinutes = !string.IsNullOrEmpty(m.ReminderMinutesJson)
                    ? System.Text.Json.JsonSerializer.Deserialize<List<int>>(m.ReminderMinutesJson)
                    : new List<int>(),
                Participants = m.Participants.Select(p => new ParticipantDto
                {
                    UserId = p.UserId,
                    UserName = p.User != null ? $"{p.User.LastName} {p.User.FirstName}" : "",
                    IsConfirmed = p.IsConfirmed,
                    ConfirmedAt = p.ConfirmedAt
                }).ToList()
            }).ToList();

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetMeeting(int id)
        {
            var meeting = await _context.Meetings
                .Include(m => m.Deal)
                    .ThenInclude(d => d.Client)
                .Include(m => m.Organizer)
                .Include(m => m.Participants)
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (meeting == null)
                return NotFound(new { message = "Встреча не найдена" });

            var result = new MeetingDto
            {
                Id = meeting.Id,
                DealId = meeting.DealId,
                DealTitle = meeting.Deal?.Title ?? "",
                ClientName = meeting.Deal?.Client?.FullName ?? "",
                Title = meeting.Title,
                Type = meeting.Type.ToString(),
                StartTime = meeting.StartTime,
                EndTime = meeting.EndTime,
                Location = meeting.Location,
                VideoLink = meeting.VideoLink,
                Status = meeting.Status.ToString(),
                Outcome = meeting.Outcome,
                Comment = meeting.Comment,
                ReminderMinutes = !string.IsNullOrEmpty(meeting.ReminderMinutesJson)
                    ? System.Text.Json.JsonSerializer.Deserialize<List<int>>(meeting.ReminderMinutesJson)
                    : new List<int>(),
                OrganizerId = meeting.OrganizerId,
                OrganizerName = meeting.Organizer != null ? $"{meeting.Organizer.LastName} {meeting.Organizer.FirstName}" : "",
                Participants = meeting.Participants.Select(p => new ParticipantDto
                {
                    UserId = p.UserId,
                    UserName = p.User != null ? $"{p.User.LastName} {p.User.FirstName}" : "",
                    IsConfirmed = p.IsConfirmed,
                    ConfirmedAt = p.ConfirmedAt
                }).ToList()
            };

            return Ok(result);
        }

        [HttpGet("deal/{dealId}")]
        public async Task<IActionResult> GetDealMeetings(int dealId)
        {
            var meetings = await _context.Meetings
                .Include(m => m.Deal)
                .Include(m => m.Organizer)
                .Where(m => m.DealId == dealId)
                .OrderBy(m => m.StartTime)
                .Select(m => new MeetingDto
                {
                    Id = m.Id,
                    DealId = m.DealId,
                    DealTitle = m.Deal != null ? m.Deal.Title : "",
                    Title = m.Title,
                    Type = m.Type.ToString(),
                    StartTime = m.StartTime,
                    EndTime = m.EndTime,
                    Location = m.Location,
                    VideoLink = m.VideoLink,
                    Status = m.Status.ToString(),
                    Outcome = m.Outcome,
                    OrganizerId = m.OrganizerId,
                    OrganizerName = m.Organizer != null ? $"{m.Organizer.LastName} {m.Organizer.FirstName}" : ""
                })
                .ToListAsync();

            return Ok(meetings);
        }

        [HttpPost]
        public async Task<IActionResult> CreateMeeting([FromBody] CreateMeetingDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var meeting = new Meeting
                {
                    DealId = dto.DealId,
                    Title = dto.Title,
                    Type = (MeetingType)dto.Type,
                    StartTime = dto.StartTime.ToUniversalTime(),
                    EndTime = dto.EndTime.ToUniversalTime(),
                    Location = dto.Location,
                    VideoLink = dto.VideoLink,
                    Status = MeetingStatus.Scheduled,
                    OrganizerId = userId,
                    Comment = dto.Comment,
                    ReminderMinutesJson = dto.ReminderMinutes != null && dto.ReminderMinutes.Any()
                        ? System.Text.Json.JsonSerializer.Serialize(dto.ReminderMinutes)
                        : null
                };

                _context.Meetings.Add(meeting);
                await _context.SaveChangesAsync();

                // Добавляем участников
                foreach (var participantId in dto.ParticipantIds)
                {
                    var participant = new MeetingParticipant
                    {
                        MeetingId = meeting.Id,
                        UserId = participantId,
                        IsConfirmed = participantId == userId
                    };
                    _context.MeetingParticipants.Add(participant);
                }

                await _context.SaveChangesAsync();

                return Ok(new { id = meeting.Id, message = "Встреча создана" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка при создании встречи", error = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateMeeting(int id, [FromBody] UpdateMeetingDto dto)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var meeting = await _context.Meetings
                    .Include(m => m.Participants)
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (meeting == null)
                    return NotFound(new { message = "Встреча не найдена" });

                if (meeting.OrganizerId != userId)
                    return Forbid("Только организатор может редактировать встречу");

                // ОБНОВЛЯЕМ ВСЕ ПОЛЯ
                meeting.DealId = dto.DealId;
                meeting.Title = dto.Title;
                meeting.Type = (MeetingType)dto.Type;
                meeting.StartTime = dto.StartTime.ToUniversalTime();
                meeting.EndTime = dto.EndTime.ToUniversalTime();
                meeting.Location = dto.Location;
                meeting.VideoLink = dto.VideoLink;
                meeting.Comment = dto.Comment;
                meeting.Outcome = dto.Outcome;

                // Сохраняем напоминания как JSON
                if (dto.ReminderMinutes != null && dto.ReminderMinutes.Any())
                {
                    meeting.ReminderMinutesJson = System.Text.Json.JsonSerializer.Serialize(dto.ReminderMinutes);
                }
                else
                {
                    meeting.ReminderMinutesJson = null;
                }

                // Обновляем участников
                if (meeting.Participants != null && meeting.Participants.Any())
                {
                    _context.MeetingParticipants.RemoveRange(meeting.Participants);
                }

                foreach (var participantId in dto.ParticipantIds)
                {
                    var participant = new MeetingParticipant
                    {
                        MeetingId = meeting.Id,
                        UserId = participantId,
                        IsConfirmed = participantId == userId
                    };
                    _context.MeetingParticipants.Add(participant);
                }

                await _context.SaveChangesAsync();

                return Ok(new { message = "Встреча обновлена", id = meeting.Id });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка при обновлении встречи", error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMeeting(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var meeting = await _context.Meetings
                .Include(m => m.Participants)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (meeting == null)
                return NotFound(new { message = "Встреча не найдена" });

            // Проверяем, что пользователь является организатором
            if (meeting.OrganizerId != userId)
                return Forbid("Только организатор может удалить встречу");

            // Удаляем участников
            _context.MeetingParticipants.RemoveRange(meeting.Participants);

            // Удаляем встречу
            _context.Meetings.Remove(meeting);

            await _context.SaveChangesAsync();

            return Ok(new { message = "Встреча успешно удалена" });
        }

        [HttpPut("{id}/confirm")]
        public async Task<IActionResult> ConfirmMeeting(int id, [FromBody] ConfirmMeetingDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var participant = await _context.MeetingParticipants
                .FirstOrDefaultAsync(p => p.MeetingId == id && p.UserId == userId);


            if (participant == null)
                return NotFound(new { message = "Участник не найден" });

            participant.IsConfirmed = dto.IsConfirmed;
            participant.ConfirmedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Статус подтверждения обновлён" });
        }

        [HttpPut("{id}/outcome")]
        public async Task<IActionResult> UpdateOutcome(int id, [FromBody] MeetingOutcomeDto dto)
        {
            var meeting = await _context.Meetings.FindAsync(id);
            if (meeting == null)
                return NotFound(new { message = "Встреча не найдена" });

            meeting.Outcome = dto.Outcome;
            meeting.Status = MeetingStatus.Completed;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Итоги встречи сохранены" });
        }
    }
}