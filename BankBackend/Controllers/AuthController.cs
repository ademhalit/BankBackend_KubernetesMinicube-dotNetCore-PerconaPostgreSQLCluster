using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BankBackend.Data;
using BankBackend.Models;
using System.Security.Cryptography;
using System.Text;

namespace BankBackend.Controllers
{
    // Giriş Modeli
    public class LoginModel
    {
        public string TcKimlikNo { get; set; }
        public string Sifre { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly BankDbContext _context;

        public AuthController(BankDbContext context)
        {
            _context = context;
        }

        [HttpPost("giris")]
        public async Task<IActionResult> GirisYap([FromBody] LoginModel model)
        {
            if (string.IsNullOrEmpty(model.TcKimlikNo) || string.IsNullOrEmpty(model.Sifre))
            {
                return BadRequest("TC Kimlik ve Şifre boş olamaz.");
            }

            var kullanici = await _context.Musterilers.FirstOrDefaultAsync(m => m.TcKimlikNo == model.TcKimlikNo);

            if (kullanici == null)
            {
                return Unauthorized("Kullanıcı bulunamadı.");
            }

            string girilenSifreHash = ComputeSha256Hash(model.Sifre);
            bool sifreDogruMu = false;
            bool sifreGuncellenmeli = false;

            string dbSifre = kullanici.Sifre?.Trim();

            if (dbSifre == girilenSifreHash)
            {
                sifreDogruMu = true;
            }
            else if (dbSifre == model.Sifre)
            {
                sifreDogruMu = true;
                sifreGuncellenmeli = true;
            }

            if (!sifreDogruMu)
            {
                return Unauthorized("Şifre hatalı.");
            }

            if (sifreGuncellenmeli)
            {
                try
                {
                    kullanici.Sifre = girilenSifreHash;
                    await _context.SaveChangesAsync();
                }
                catch
                {
                    // Hata olsa bile girişi engellemiyoruz
                }
            }

            return Ok(new
            {
                MusteriId = kullanici.MusteriId,
                Ad = kullanici.Ad,
                Soyad = kullanici.Soyad,
                Rol = kullanici.Rol,
                Mesaj = "Giriş Başarılı"
            });
        }

        // Yardımcı Metod: SHA256 Hashleme
        private static string ComputeSha256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));

                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}