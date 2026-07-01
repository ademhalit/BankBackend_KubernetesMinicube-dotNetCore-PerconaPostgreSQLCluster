using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BankBackend.Data;
using BankBackend.Models;
using System;
using System.Threading.Tasks;

namespace BankBackend.Controllers
{
    // Request Modeli
    public class TransferRequest
    {
        public int GonderenId { get; set; }
        public int AliciId { get; set; }
        public decimal Miktar { get; set; }
        public string? Aciklama { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class TransferController : ControllerBase // Class adını düzelttim ama dosya adı aynı kalabilir
    {
        private readonly BankDbContext _context;

        public TransferController(BankDbContext context)
        {
            _context = context;
        }

        [HttpPost("yap")]
        public async Task<IActionResult> ParaTransferiYap([FromBody] TransferRequest request)
        {
            // 1. Validasyonlar
            if (request.GonderenId == request.AliciId)
                return BadRequest(new { Hata = "Kendinize transfer için 'Virman' kullanın veya farklı hesap seçin." });

            if (request.Miktar <= 0)
                return BadRequest(new { Hata = "Transfer miktarı 0'dan büyük olmalıdır." });

            // TRANSACTION BAŞLATIYORUZ (Atomik İşlem)
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 2. Hesapları Getir
                var gonderenHesap = await _context.Hesaplars.FindAsync(request.GonderenId);
                var aliciHesap = await _context.Hesaplars.FindAsync(request.AliciId);

                if (gonderenHesap == null) throw new Exception("Gönderen hesap bulunamadı.");
                if (aliciHesap == null) throw new Exception("Alıcı hesap bulunamadı.");

                // 3. Bakiye Kontrolü
                if (gonderenHesap.Bakiye < request.Miktar)
                    throw new Exception("Yetersiz bakiye.");

                // 4. Parayı Aktar
                gonderenHesap.Bakiye -= request.Miktar;
                aliciHesap.Bakiye += request.Miktar;

                // 5. İşlem Kaydı (Log)
                var islem = new IslemHareketleri
                {
                    GonderenHesapId = request.GonderenId,
                    AliciHesapId = request.AliciId,
                    Miktar = request.Miktar,
                    IslemTarihi = DateTime.UtcNow,
                    Aciklama = string.IsNullOrEmpty(request.Aciklama) ? "Para Transferi" : request.Aciklama
                };

                _context.IslemHareketleris.Add(islem);

                // 6. Kaydet ve Onayla
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { Mesaj = "Transfer başarıyla gerçekleşti.", YeniBakiye = gonderenHesap.Bakiye });
            }
            catch (Exception ex)
            {
                // Hata durumunda her şeyi geri al (Rollback)
                await transaction.RollbackAsync();
                return BadRequest(new { Hata = ex.Message });
            }
        }
    }
}