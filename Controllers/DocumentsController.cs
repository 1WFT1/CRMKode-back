using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CRMKode.Data;
using CRMKode.Models;
using System.Security.Claims;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Document = CRMKode.Models.Document;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public DocumentsController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
            QuestPDF.Settings.License = LicenseType.Community;
        }



        [HttpPost("generate-kp")]
        public async Task<IActionResult> GenerateKp([FromBody] GenerateKpRequest request)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var deal = await _context.Deals
                    .Include(d => d.Client)
                    .Include(d => d.Manager)
                    .FirstOrDefaultAsync(d => d.Id == request.DealId);

                if (deal == null)
                    return NotFound(new { message = "Сделка не найдена" });

                // Генерируем номер документа
                var documentNumber = $"КП-{DateTime.Now:yyyyMMdd}-{new Random().Next(1000, 9999)}";

                // Создаём запись в БД
                var document = new Document
                {
                    Type = DocumentType.CommercialOffer,
                    DealId = request.DealId,
                    DocumentNumber = documentNumber,
                    CreatedAt = DateTime.UtcNow,
                    ValidUntil = request.ValidUntil?.ToUniversalTime(),
                    Currency = "RUB",
                    TotalAmount = request.Items.Sum(i => i.Quantity * i.Price),
                    FilePath = $"documents/kp/{documentNumber}.pdf",
                    IsSent = false,
                    Comment = request.Comment
                };

                _context.Documents.Add(document);
                await _context.SaveChangesAsync();

                // Генерируем PDF
                var pdfBytes = GeneratePdf(request, deal, document);

                // Сохраняем PDF на сервере
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "documents", "kp");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var filePath = Path.Combine(uploadsFolder, $"{documentNumber}.pdf");
                await System.IO.File.WriteAllBytesAsync(filePath, pdfBytes);

                // Обновляем путь в БД
                document.FilePath = $"documents/kp/{documentNumber}.pdf";
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "КП успешно сформировано",
                    documentNumber = document.DocumentNumber,
                    totalAmount = document.TotalAmount,
                    id = document.Id
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка при формировании КП", error = ex.Message, stackTrace = ex.StackTrace });
            }
        }

        private byte[] GeneratePdf(GenerateKpRequest request, Deal deal, Models.Document document)
        {
            using var ms = new MemoryStream();

            var pdfBytes = QuestPDF.Fluent.Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily("Arial"));

                    page.Header()
                        .AlignCenter()
                        .Text("КОММЕРЧЕСКОЕ ПРЕДЛОЖЕНИЕ")
                        .FontSize(18)
                        .Bold();

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            // Информация о компании
                            column.Item().Text(text =>
                            {
                                text.Span("ООО «КОДЭ»").Bold();
                                text.Line($"\nИНН: 3906900574 | КПП: 390601001");
                                text.Line($"\nЮридический адрес: г. Калининград, пр-кт Победы, зд. 81");
                                text.Line($"\nТел.: +7 (4012) 123-456 | Email: info@kode.ru");
                            });

                            column.Item().PaddingTop(20).LineHorizontal(0.5f);

                            // Информация о клиенте
                            column.Item().Text(text =>
                            {
                                text.Span("Клиент: ").Bold();
                                text.Span(deal.Client?.FullName ?? "Не указан");
                                if (deal.Manager != null)
                                {
                                    text.Line($"\nМенеджер: {deal.Manager.FirstName} {deal.Manager.LastName}");
                                }
                            });

                            column.Item().PaddingTop(10).Text(text =>
                            {
                                text.Span("№ ").Bold();
                                text.Span(document.DocumentNumber);
                                text.Span(" от ").Bold();
                                text.Span(document.CreatedAt.ToString("dd.MM.yyyy"));
                            });

                            // Таблица услуг
                            if (request.Items.Any())
                            {
                                column.Item().PaddingTop(15).Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(40);
                                        columns.RelativeColumn(3);
                                        columns.ConstantColumn(60);
                                        columns.ConstantColumn(60);
                                        columns.ConstantColumn(80);
                                        columns.ConstantColumn(80);
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell().Element(CellStyle).Text("№");
                                        header.Cell().Element(CellStyle).Text("Наименование");
                                        header.Cell().Element(CellStyle).Text("Кол-во");
                                        header.Cell().Element(CellStyle).Text("Ед.");
                                        header.Cell().Element(CellStyle).Text("Цена");
                                        header.Cell().Element(CellStyle).Text("Сумма");

                                        static IContainer CellStyle(IContainer container)
                                        {
                                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                        }
                                    });

                                    int index = 1;
                                    foreach (var item in request.Items)
                                    {
                                        table.Cell().Element(CellStyle).Text(index++.ToString());
                                        table.Cell().Element(CellStyle).Text(item.Name);
                                        table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString());
                                        table.Cell().Element(CellStyle).Text(item.Unit);
                                        table.Cell().Element(CellStyle).AlignRight().Text($"{item.Price:N0}");
                                        table.Cell().Element(CellStyle).AlignRight().Text($"{item.Total:N0}");

                                        static IContainer CellStyle(IContainer container)
                                        {
                                            return container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);
                                        }
                                    }

                                    // Итоговая строка
                                    var totalRowStyle = (IContainer container) => container.BorderTop(1).BorderColor(Colors.Grey.Lighten2).Padding(5);

                                    table.Cell().ColumnSpan(5).Element(totalRowStyle).AlignRight().Text("ИТОГО:");
                                    table.Cell().Element(totalRowStyle).AlignRight().Text($"{request.Items.Sum(i => i.Total):N0}");
                                });

                                column.Item().PaddingTop(10).AlignRight().Text("Без НДС");
                            }

                            // Срок действия
                            if (request.ValidUntil.HasValue)
                            {
                                column.Item().PaddingTop(20).Text($"Срок действия предложения: до {request.ValidUntil.Value:dd.MM.yyyy}");
                            }

                            // Комментарий
                            if (!string.IsNullOrEmpty(request.Comment))
                            {
                                column.Item().PaddingTop(20).Text(text =>
                                {
                                    text.Span("Комментарий: ").Bold();
                                    text.Span(request.Comment);
                                });
                            }
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("© ООО «КОДЭ» ");
                            x.Span(DateTime.Now.Year.ToString());
                            x.Span(" — Все права защищены");
                        });
                });
            }).GeneratePdf();

            return pdfBytes;
        }

        [HttpGet("deal/{dealId}")]
        public async Task<IActionResult> GetDealDocuments(int dealId)
        {
            var documents = await _context.Documents
                .Where(d => d.DealId == dealId)
                .OrderByDescending(d => d.CreatedAt)
                .ToListAsync();

            return Ok(documents);
        }

        [HttpGet("{id}/download")]
        public async Task<IActionResult> DownloadDocument(int id)
        {
            var document = await _context.Documents.FindAsync(id);
            if (document == null)
                return NotFound();

            var filePath = Path.Combine(_environment.WebRootPath ?? "wwwroot", document.FilePath);
            if (!System.IO.File.Exists(filePath))
                return NotFound(new { message = "Файл не найден" });

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, "application/pdf", $"{document.DocumentNumber}.pdf");
        }
    }

    public class GenerateKpRequest
    {
        public int DealId { get; set; }
        public List<KpItemDto> Items { get; set; } = new List<KpItemDto>();
        public DateTime? ValidUntil { get; set; }
        public string? Comment { get; set; }
    }

    public class KpItemDto
    {
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Unit { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal Total { get; set; }
    }
}