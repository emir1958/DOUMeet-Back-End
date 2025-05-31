using Data;
using Data.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DouMeet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KanalController : ControllerBase
    {
        private readonly DatabaseContext _context;

        public KanalController(DatabaseContext context)
        {
            _context = context;
        }
        [HttpGet("liste")]
        public IActionResult KanalListesi()
        {
            var channels = _context.Kanal.ToList();
            return Ok(channels);
        }
        [HttpGet("kayitlikanalliste")]
        public IActionResult KayitliKanalListesi()
        {
            var kullaniciID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var kullanici = _context.Kullanici.FirstOrDefault(u => u.KullaniciID == int.Parse(kullaniciID));
            if (kullanici == null)
            {
                return NotFound("Kullanıcı bulunamadı.");
            }

            var katildigimizKanallar = _context.KatildigimizKanallar
                .Where(x => x.KullaniciID == kullanici.KullaniciID)
                .Include(x => x.Kanals) // Kanal ilişkisini yüklüyoruz
                .Select(x => new
                {
                    x.KanalID,
                    KanalAdi = x.Kanals.KanalAdi, 
                    KanalAciklamasi = x.Kanals.KanalAciklamasi, 
                    KatilmaTarihi = x.Tarih,
                    x.Kanals.ResimUrl,
                    x.Kanals.KanalTipi,
                })
                .ToList();

            return Ok(katildigimizKanallar);
        }
        [HttpPost("join")]
        public IActionResult KanalaKatil([FromQuery] int? kanalID)
        {
            var kullaniciID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var user = _context.Kullanici.FirstOrDefault(u => u.KullaniciID ==int.Parse(kullaniciID));
            if (user == null)
                return Unauthorized(new { message = "Kullanıcı bulunamadı." });

            var kanal = _context.Kanal.FirstOrDefault(c => c.KanalID == kanalID);
            if (kanal == null)
                return NotFound(new { message = "Kanal bulunamadı." });

            var existingEntry = _context.KatildigimizKanallar
                .FirstOrDefault(kc => kc.KullaniciID == user.KullaniciID && kc.KanalID == kanalID);
            if (existingEntry != null)
                return BadRequest(new { message = "Bu kanala zaten katıldınız." });

            var katilim = new KatildigimizKanallar
            {
                KullaniciID = user.KullaniciID,
                KanalID = kanal.KanalID,
                Tarih=DateTime.Now,
            };

            _context.KatildigimizKanallar.Add(katilim);
            _context.SaveChanges();

            return Ok(new { message = $"Kullanıcı {user.AdSoyad}, {kanal.KanalAdi} kanalına katıldı." });
        }
       
    }
}
