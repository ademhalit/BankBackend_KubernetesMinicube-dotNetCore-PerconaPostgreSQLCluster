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
    public class MusterilersController : ControllerBase
    {
        private readonly BankDbContext _context;

        public MusterilersController(BankDbContext context)
        {
            _context = context;
        }

        // GET: api/Musterilers
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Musteriler>>> GetMusterilers()
        {
            return await _context.Musterilers.ToListAsync();
        }

        // GET: api/Musterilers/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Musteriler>> GetMusteriler(int id)
        {
            var musteriler = await _context.Musterilers.FindAsync(id);

            if (musteriler == null)
            {
                return NotFound();
            }

            return musteriler;
        }

        // GET: api/Musterilers/Ara?term=ahmet
        [HttpGet("Ara")]
        public async Task<ActionResult<IEnumerable<Musteriler>>> Ara([FromQuery] string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return await _context.Musterilers.ToListAsync();
            }

            term = term.Trim().ToLower();
            
            // Eğer aranan terim bir sayıysa (ID olabilir), onu int'e çevirmeyi dene
            bool isNumeric = int.TryParse(term, out int searchId);

            var query = _context.Musterilers.AsQueryable();

            if (isNumeric)
            {
                // AKILLI ARAMA MANTIĞI:
                // Eğer girilen sayı 3 basamaktan kısaysa (örn: "1", "25"), SADECE ID ara.
                // Çünkü kimse TC'sinin sadece ilk 1-2 hanesini aratıp binlerce sonuç görmek istemez.
                if (term.Length < 3)
                {
                    query = query.Where(m => m.MusteriId == searchId);
                }
                else
                {
                    // 3 hane ve üstü ise hem ID hem TC (ile başlayan) ara
                    query = query.Where(m => m.MusteriId == searchId ||
                                             m.TcKimlikNo.StartsWith(term));
                }
            }
            else
            {
                // Sayı değilse (Metin): Ad, Soyad veya TC içinde ara
                query = query.Where(m => m.Ad.ToLower().Contains(term) ||
                                         m.Soyad.ToLower().Contains(term) ||
                                         m.TcKimlikNo.Contains(term));
            }

            return await query.ToListAsync();
        }

        // GET: api/Musterilers/Istatistik
        [HttpGet("Istatistik")]
        public async Task<ActionResult<object>> GetIstatistik()
        {
            // STORED PROCEDURE KULLANIMI
            // Veritabanındaki 'sp_GenelIstatistik' fonksiyonunu çağırıyoruz.
            var istatistik = await _context.GenelIstatistikler
                                           .FromSqlRaw("SELECT * FROM bankapp.sp_GenelIstatistik()")
                                           .FirstOrDefaultAsync();

            if (istatistik == null) return NotFound();

            return new { 
                ToplamMusteri = istatistik.toplam_musteri, 
                ToplamPara = istatistik.toplam_para,
                ToplamIslem = istatistik.toplam_islem,
                ToplamRisk = istatistik.toplam_risk
            };
        }

        // PUT: api/Musterilers/5/Rol
        [HttpPut("{id}/Rol")]
        public async Task<IActionResult> UpdateRol(int id, [FromBody] string yeniRol)
        {
            var musteri = await _context.Musterilers.FindAsync(id);
            if (musteri == null) return NotFound();

            musteri.Rol = yeniRol?.ToUpper(); // Rolleri hep büyük harf tutalım
            await _context.SaveChangesAsync();

            return Ok(new { Mesaj = "Rol güncellendi." });
        }

        // PUT: api/Musterilers/5
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPut("{id}")]
        public async Task<IActionResult> PutMusteriler(int id, Musteriler musteriler)
        {
            if (id != musteriler.MusteriId)
            {
                return BadRequest();
            }

            _context.Entry(musteriler).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MusterilerExists(id))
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

        // POST: api/Musterilers
        // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
        [HttpPost]
        public async Task<ActionResult<Musteriler>> PostMusteriler(Musteriler musteriler)
        {
            _context.Musterilers.Add(musteriler);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetMusteriler", new { id = musteriler.MusteriId }, musteriler);
        }

        // DELETE: api/Musterilers/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMusteriler(int id)
        {
            var musteriler = await _context.Musterilers.FindAsync(id);
            if (musteriler == null)
            {
                return NotFound();
            }

            _context.Musterilers.Remove(musteriler);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool MusterilerExists(int id)
        {
            return _context.Musterilers.Any(e => e.MusteriId == id);
        }
    }
}
