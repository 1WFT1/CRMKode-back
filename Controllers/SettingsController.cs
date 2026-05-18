using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CRMKode.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,HeadOfSales")]
    public class SettingsController : ControllerBase
    {
        // Настройки прогноза (хранятся в памяти или в БД)
        private static ForecastSettings _forecastSettings = new ForecastSettings
        {
            KpCoefficient = 0.3,
            NegotiationCoefficient = 0.6
        };

        // Настройки зависших сделок
        private static StalledSettings _stalledSettings = new StalledSettings
        {
            NewLeadMaxDays = 2,
            InWorkMaxDays = 7,
            KpSentMaxDays = 14,
            NegotiationsMaxDays = 30,
            InvoiceSentMaxDays = 14
        };

        [HttpGet("forecast")]
        public IActionResult GetForecastSettings()
        {
            return Ok(_forecastSettings);
        }

        [HttpPut("forecast")]
        public IActionResult UpdateForecastSettings([FromBody] ForecastSettings settings)
        {
            _forecastSettings.KpCoefficient = settings.KpCoefficient;
            _forecastSettings.NegotiationCoefficient = settings.NegotiationCoefficient;
            return Ok(new { message = "Настройки прогноза обновлены" });
        }

        [HttpGet("stalled")]
        public IActionResult GetStalledSettings()
        {
            return Ok(_stalledSettings);
        }

        [HttpPut("stalled")]
        public IActionResult UpdateStalledSettings([FromBody] StalledSettings settings)
        {
            _stalledSettings.NewLeadMaxDays = settings.NewLeadMaxDays;
            _stalledSettings.InWorkMaxDays = settings.InWorkMaxDays;
            _stalledSettings.KpSentMaxDays = settings.KpSentMaxDays;
            _stalledSettings.NegotiationsMaxDays = settings.NegotiationsMaxDays;
            _stalledSettings.InvoiceSentMaxDays = settings.InvoiceSentMaxDays;
            return Ok(new { message = "Настройки зависших сделок обновлены" });
        }
    }

    public class ForecastSettings
    {
        public double KpCoefficient { get; set; } = 0.3;
        public double NegotiationCoefficient { get; set; } = 0.6;
    }

    public class StalledSettings
    {
        public int NewLeadMaxDays { get; set; } = 2;
        public int InWorkMaxDays { get; set; } = 7;
        public int KpSentMaxDays { get; set; } = 14;
        public int NegotiationsMaxDays { get; set; } = 30;
        public int InvoiceSentMaxDays { get; set; } = 14;
    }
}