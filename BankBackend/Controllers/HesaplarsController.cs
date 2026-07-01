using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BankBackend.Data;
using BankBackend.Models;

namespace BankBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HesaplarsController : ControllerBase
    {
        private readonly BankDbContext _context;

        public HesaplarsController(BankDbContext context)
        {
            _context = context;
        }

        // GET: api/Hesaplars
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Hesaplar>>> GetHesaplars()
        {
            // Müşteri bilgisini de (Ad, Soyad vb.) veriye dahil ediyoruz
            return await _context.Hesaplars.Include(h => h.Musteri).ToListAsync();
        }

        // GET: api/Hesaplars/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Hesaplar>> GetHesaplar(int id)
        {
            var hesaplar = await _context.Hesaplars.Include(h => h.Musteri).FirstOrDefaultAsync(h => h.HesapId == id);

            if (hesaplar == null)
            {
                return NotFound();
            }

            return hesaplar;
        }

        // YENİ: Belirli bir müşterinin tüm hesaplarını getir
        // GET: api/Hesaplars/Musteri/1
        [HttpGet("Musteri/{musteriId}")]
        public async Task<ActionResult<IEnumerable<Hesaplar>>> GetHesaplarByMusteri(int musteriId)
        {
            var musteriHesaplari = await _context.Hesaplars
                                                 .Include(h => h.Musteri)
                                                 .Where(h => h.MusteriId == musteriId)
                                                 .OrderBy(h => h.HesapId) // SIRALAMA SABİTLENDİ
                                                 .ToListAsync();

            if (musteriHesaplari == null || !musteriHesaplari.Any())
            {
                return NotFound("Bu müşteriye ait hesap bulunamadı.");
            }

            return musteriHesaplari;
        }

        // PUT: api/Hesaplars/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutHesaplar(int id, Hesaplar hesaplar)
        {
            if (id != hesaplar.HesapId)
            {
                return BadRequest();
            }

            _context.Entry(hesaplar).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!HesaplarExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // POST: api/Hesaplars
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Hesaplar>> PostHesaplar(Hesaplar hesaplar)
        {
            try
            {
                // Otomatik atamalar
                if (hesaplar.OlusturmaTarihi == null)
                {
                    hesaplar.OlusturmaTarihi = DateTime.UtcNow;
                }
                
                if (hesaplar.AktifMi == null)
                {
                    hesaplar.AktifMi = true;
                }

                _context.Hesaplars.Add(hesaplar);
                await _context.SaveChangesAsync();

                return CreatedAtAction("GetHesaplar", new { id = hesaplar.HesapId }, hesaplar);
            }
            catch (Exception ex)
            {
                return Problem($"Hata Detayı: {ex.Message} | İç Hata: {ex.InnerException?.Message}");
            }
        }

        // POST: api/Hesaplars/ParaYatir
        [HttpPost("ParaYatir")]
        public async Task<IActionResult> ParaYatir(int hesapId, decimal miktar)
        {
            if (miktar <= 0) return BadRequest("Miktar 0'dan büyük olmalı.");

            var hesap = await _context.Hesaplars.FindAsync(hesapId);
            if (hesap == null) return NotFound("Hesap bulunamadı.");

            // Bakiyeyi artır
            hesap.Bakiye = (hesap.Bakiye ?? 0) + miktar;

            // İşlem kaydı (ATM'den Giriş)
            var islem = new IslemHareketleri
            {
                AliciHesapId = hesapId,
                GonderenHesapId = null, // ATM/Gişe
                Miktar = miktar,
                IslemTarihi = DateTime.UtcNow,
                Aciklama = "ATM Para Yatırma"
            };

            _context.IslemHareketleris.Add(islem);
            await _context.SaveChangesAsync();

            return Ok(new { Mesaj = "Para yatırıldı.", YeniBakiye = hesap.Bakiye });
        }

        // POST: api/Hesaplars/ParaCek
        [HttpPost("ParaCek")]
        public async Task<IActionResult> ParaCek(int hesapId, decimal miktar)
        {
            if (miktar <= 0) return BadRequest("Miktar 0'dan büyük olmalı.");

            var hesap = await _context.Hesaplars.FindAsync(hesapId);
            if (hesap == null) return NotFound("Hesap bulunamadı.");

            if (hesap.Bakiye < miktar) return BadRequest("Yetersiz bakiye.");

            // Bakiyeyi azalt
            hesap.Bakiye -= miktar;

            // İşlem kaydı (ATM'den Çıkış)
            var islem = new IslemHareketleri
            {
                AliciHesapId = null, // ATM/Gişe
                GonderenHesapId = hesapId,
                Miktar = miktar,
                IslemTarihi = DateTime.UtcNow,
                Aciklama = "ATM Para Çekme"
            };

            _context.IslemHareketleris.Add(islem);
            await _context.SaveChangesAsync();

            return Ok(new { Mesaj = "Para çekildi.", YeniBakiye = hesap.Bakiye });
        }

        // DELETE: api/Hesaplars/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHesaplar(int id)
        {
            var hesaplar = await _context.Hesaplars.FindAsync(id);
            if (hesaplar == null)
            {
                return NotFound();
            }

            _context.Hesaplars.Remove(hesaplar);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool HesaplarExists(int id)
        {
            return _context.Hesaplars.Any(e => e.HesapId == id);
        }
    }
}
