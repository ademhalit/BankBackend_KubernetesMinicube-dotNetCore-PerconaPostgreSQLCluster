using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BankBackend.Data;
using BankBackend.Models;

namespace BankBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RiskMasasiController : ControllerBase
    {
        private readonly BankDbContext _context;

        public RiskMasasiController(BankDbContext context)
        {
            _context = context;
        }

        // GET: api/RiskMasasi
        // Yönetici bu linke gidince tüm trigger loglarını görecek
        [HttpGet]
        public async Task<ActionResult<IEnumerable<dynamic>>> GetRiskKayitlari()
        {
            // Tablo adın scaffolding'de 'RiskMasasis' veya 'risk_masasi' olabilir.
            // _context. nokta koyunca çıkan ismi seç.
            // Eğer hata alırsan Models klasörüne bakıp Class adını kontrol et.
            return await _context.RiskMasasis
                                 .OrderByDescending(r => r.OlayTarihi) // En yeniler üstte
                                 .ToListAsync();
        }
    }
}