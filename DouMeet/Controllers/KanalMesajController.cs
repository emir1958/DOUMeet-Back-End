using Data;
using Data.Model;
using DouMeet.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DouMeet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KanalMesajController : ControllerBase
    {
        private readonly DatabaseContext _context;

        public KanalMesajController(DatabaseContext context)
        {
            _context = context;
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
        [Authorize]
        [HttpPost("foto-gonder")]
        public async Task<IActionResult> FotoGonder([FromForm] FotoGonderDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            if (dto.resim == null || dto.resim.Length == 0)
                return BadRequest("Fotoğraf dosyası eksik.");

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
            if (!Directory.Exists(uploads))
                Directory.CreateDirectory(uploads);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(dto.resim.FileName);
            var filePath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.resim.CopyToAsync(stream);
            }

            var mesaj = new KanalMesaj
            {
                KanalId = dto.kanalId,
                GonderenId = userId,
                Icerik = $"[img]/uploads/{fileName}",
                GonderilmeZamani = DateTime.Now
            };

            _context.KanalMesajlari.Add(mesaj);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mesaj.Icerik,
                mesaj.GonderilmeZamani
            });
        }

        [Authorize]
        [HttpPost("dosya-gonder")]
        public async Task<IActionResult> DosyaGonder([FromForm] DosyaGonderDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            if (dto.dosya == null || dto.dosya.Length == 0)
                return BadRequest("Dosya eksik.");

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
            if (!Directory.Exists(uploads))
                Directory.CreateDirectory(uploads);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(dto.dosya.FileName);
            var filePath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.dosya.CopyToAsync(stream);
            }

            var mesaj = new KanalMesaj
            {
                KanalId = dto.kanalId,
                GonderenId = userId,
                Icerik = $"[file]/uploads/{fileName}",
                GonderilmeZamani = DateTime.Now
            };

            _context.KanalMesajlari.Add(mesaj);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mesaj.Icerik,
                mesaj.GonderilmeZamani
            });
        }



    }
}
