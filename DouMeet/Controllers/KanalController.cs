using Data;
using Data.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using DouMeet.Models;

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
        [HttpGet("detay/{kanalId}")]
        public async Task<IActionResult> KanalDetay(int kanalId)
        {
            var kanal = await _context.Kanal
                .Include(k => k.Mesajlar)
                .ThenInclude(m => m.Gonderen)
                .FirstOrDefaultAsync(k => k.KanalID == kanalId);

            if (kanal == null)
                return NotFound(new { Message = "Kanal bulunamadı." });

            return Ok(new
            {
                kanal.KanalID,
                kanal.KanalAdi,
                kanal.ResimUrl,
                Mesajlar = kanal.Mesajlar
                    .OrderBy(m => m.GonderilmeZamani)
                    .Select(m => new
                    {
                        m.KanalMesajID,
                        m.Icerik,
                        m.GonderilmeZamani,
                        m.GonderenId,
                        m.Gonderen.AdSoyad,
                        m.Gonderen.ProfilImageUrl
                    })
            });
        }
        [Authorize]
        [HttpPost("mesaj-gonder")]
        public async Task<IActionResult> MesajGonder([FromBody] KanalMesajGonderModel model)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var kanalVarMi = await _context.Kanal.AnyAsync(k => k.KanalID == model.KanalId);
            if (!kanalVarMi) return NotFound(new { Message = "Kanal bulunamadı." });

            var mesaj = new KanalMesaj
            {
                KanalId = model.KanalId,
                GonderenId = userId,
                Icerik = model.Icerik,
                GonderilmeZamani = DateTime.Now
            };

            _context.KanalMesajlari.Add(mesaj);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Mesaj gönderildi." });
        }
        [Authorize]
        [HttpGet("katildigim-kanallar-mesajlar")]
        public async Task<IActionResult> KatildigimKanallarMesajlar()
        {
            var kullaniciID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            // Kullanıcının katıldığı kanal ID'leri
            var kanalIdleri = await _context.KatildigimizKanallar
                .Where(k => k.KullaniciID == kullaniciID)
                .Select(k => k.KanalID)
                .ToListAsync();

            // Bu kanallardaki son mesajlar ve kanal bilgileri
            var kanalMesajlari = await _context.Kanal
                .Where(k => kanalIdleri.Contains(k.KanalID))
                .Include(k => k.Mesajlar.OrderByDescending(m => m.GonderilmeZamani).Take(1)) // sadece son mesaj
                    .ThenInclude(m => m.Gonderen)
                .ToListAsync();

            var sonuc = kanalMesajlari
                .Where(k => k.Mesajlar.Any())
                .Select(k => {
                    var mesaj = k.Mesajlar.FirstOrDefault();
                    return new
                    {
                        Tip = 2, // kanal olduğunu belirtmek için
                        ID = k.KanalID,
                        AdSoyad = k.KanalAdi,
                        ResimUrl = k.ResimUrl,
                        SonMesaj = mesaj?.Icerik ?? "",
                        GonderilenTarih = mesaj?.GonderilmeZamani,
                        GonderenAdSoyad = mesaj?.Gonderen?.AdSoyad,
                        GonderenId = mesaj?.GonderenId
                    };
                });

            return Ok(sonuc);
        }
        [HttpGet("kanalMesajlari/{kanalId}")]
        public async Task<IActionResult> KanalMesajlari(int kanalId)
        {
            var mesajlar = await _context.KanalMesajlari
                .Where(m => m.KanalId == kanalId)
                .OrderBy(m => m.GonderilmeZamani)
                .Include(m => m.Gonderen)
                .Select(m => new
                {
                    kullaniciId = m.GonderenId,
                    kullaniciAdi = m.Gonderen.AdSoyad,
                    profilResmi = m.Gonderen.ProfilImageUrl,
                    mesajIcerigi = m.Icerik,
                    gonderilmeTarihi = m.GonderilmeZamani
                })
                .ToListAsync();

            return Ok(mesajlar);
        }


    }
}
