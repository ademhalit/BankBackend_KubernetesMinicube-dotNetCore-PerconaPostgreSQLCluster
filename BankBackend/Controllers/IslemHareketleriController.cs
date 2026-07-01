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
    public class IslemHareketleriController : ControllerBase
    {
        private readonly BankDbContext _context;

        public IslemHareketleriController(BankDbContext context)
        {
            _context = context;
        }

        // GET: api/IslemHareketleri/Musteri/1
        [HttpGet("Musteri/{musteriId}")]
        public async Task<ActionResult<IEnumerable<object>>> GetSonIslemler(int musteriId)
        {
            // 1. Müşterinin hesap ID'lerini bulalım
            var musteriHesapIdleri = await _context.Hesaplars
                                                   .Where(h => h.MusteriId == musteriId)
                                                   .Select(h => h.HesapId)
                                                   .ToListAsync();

            if (!musteriHesapIdleri.Any())
            {
                return Ok(new List<object>());
            }

            // 2. İşlemleri çek (Hem Giden Hem Gelen)
            // Include ile Müşteri bilgilerine kadar gidiyoruz ki Ad Soyad görebilelim
            var hamIslemler = await _context.IslemHareketleris
                                         .Include(i => i.GonderenHesap).ThenInclude(h => h.Musteri)
                                         .Include(i => i.AliciHesap).ThenInclude(h => h.Musteri)
                                         .Where(i => (i.GonderenHesapId.HasValue && musteriHesapIdleri.Contains(i.GonderenHesapId.Value)) || 
                                                     (i.AliciHesapId.HasValue && musteriHesapIdleri.Contains(i.AliciHesapId.Value)))
                                         .OrderByDescending(i => i.IslemTarihi)
                                         .Take(20) // Son 20 işlem
                                         .ToListAsync();

            // 3. Veriyi Formatla
            var islemler = hamIslemler.Select(i => {
                bool gidenPara = i.GonderenHesapId.HasValue && musteriHesapIdleri.Contains(i.GonderenHesapId.Value);
                
                string detayAciklama = i.Aciklama;
                
                // Daha anlaşılır açıklama üretme
                if (gidenPara)
                {
                    // Biz göndermişiz
                    if (i.AliciHesap != null)
                        detayAciklama = $"Giden -> {i.AliciHesap.Musteri?.Ad} {i.AliciHesap.Musteri?.Soyad} ({i.AliciHesap.HesapNo})";
                    else
                        detayAciklama = "ATM Para Çekme"; // Alıcı yoksa ATM'dir
                }
                else
                {
                    // Bize gelmiş
                    if (i.GonderenHesap != null)
                        detayAciklama = $"Gelen <- {i.GonderenHesap.Musteri?.Ad} {i.GonderenHesap.Musteri?.Soyad} ({i.GonderenHesap.HesapNo})";
                    else
                        detayAciklama = "ATM Para Yatırma"; // Gönderen yoksa ATM'dir
                }

                // Orijinal açıklama varsa onu da ekle
                if (!string.IsNullOrEmpty(i.Aciklama) && i.Aciklama != "Para Transferi")
                    detayAciklama += $" ({i.Aciklama})";

                return new 
                {
                    IslemId = i.IslemId,
                    // UTC olduğunu kesinleştiriyoruz
                    Tarih = i.IslemTarihi.HasValue ? DateTime.SpecifyKind(i.IslemTarihi.Value, DateTimeKind.Utc) : (DateTime?)null,
                    Miktar = i.Miktar,
                    Aciklama = detayAciklama,
                    GonderenId = i.GonderenHesapId,
                    AliciId = i.AliciHesapId
                };
            });

            return Ok(islemler);
        }

        // GET: api/IslemHareketleri/GunlukIslemHacmi
        // Son 7 günün işlem sayılarını getirir (Grafik için)
        [HttpGet("GunlukIslemHacmi")]
        public async Task<ActionResult<IEnumerable<object>>> GetGunlukIslemHacmi()
        {
            var baslangicTarihi = DateTime.UtcNow.AddDays(-7);

            var veriler = await _context.IslemHareketleris
                .Where(x => x.IslemTarihi >= baslangicTarihi)
                .GroupBy(x => x.IslemTarihi.Value.Date)
                .Select(g => new
                {
                    Tarih = g.Key,
                    IslemSayisi = g.Count()
                })
                .OrderBy(x => x.Tarih)
                .ToListAsync();

            return Ok(veriler);
        }
    }
}
