using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Data;
using Data.Model;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using DouMeet.Models;

namespace DouMeet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SohbetController : ControllerBase
    {
        private readonly DatabaseContext _context;
        private readonly IConfiguration _configuration;

        public SohbetController(DatabaseContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet("mesaj_listesi")]
        public async Task<ActionResult<IEnumerable<object>>> MesajlariListele()
        {
            var kullaniciID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var messages = await _context.Mesaj
                .Where(x => x.GondericiID == kullaniciID || x.AliciID == kullaniciID)
                .Select(x => new
                {
                    x.MesajID,
                    x.GondericiID,
                    x.AliciID,
                    x.Mesajimiz,
                    x.GonderilenTarih,
                    x.GondericiSildiMi,
                    x.AliciSildiMi,
                    x.HerkestenSilindiMi
                })
                .ToListAsync();

            if (!messages.Any())
            {
                return NotFound("No messages found for the given user.");
            }

            return Ok(messages);
        }

        [HttpPost("mesaj_gonder")]
        public async Task<ActionResult<Mesaj>> MesajGonder([FromBody] Mesaj mesaj)
        {
            var kullaniciID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var gondermesaj = new Mesaj
            {
                GondericiID = int.Parse(kullaniciID),
                AliciID = mesaj.AliciID,
                GonderilenTarih = DateTime.Now,
                Mesajimiz = mesaj.Mesajimiz,

            };
            _context.Mesaj.Add(gondermesaj);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(MesajlariListele), new { kullaniciId = gondermesaj.GondericiID }, mesaj);
        }
        [HttpGet("sohbet_listesi")]
        public async Task<ActionResult<IEnumerable<object>>> SohbetListesi()
        {
            var kullaniciID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var sohbetler = await _context.Mesaj
                .Where(m =>
                    (m.GondericiID == kullaniciID && !m.GondericiSildiMi) ||
                    (m.AliciID == kullaniciID && !m.AliciSildiMi)
                )
                .OrderByDescending(m => m.GonderilenTarih)
                .ToListAsync();

            var sonMesajlar = sohbetler
                .GroupBy(m => m.GondericiID == kullaniciID ? m.AliciID : m.GondericiID)
                .Select(g =>
                {
                    var mesaj = g.First();
                    var digerKullaniciId = mesaj.GondericiID == kullaniciID ? mesaj.AliciID : mesaj.GondericiID;
                    var digerKullanici = _context.Kullanici.FirstOrDefault(k => k.KullaniciID == digerKullaniciId);

                    return new
                    {
                        Tip = 1,
                        KullaniciID = digerKullanici?.KullaniciID,
                        AdSoyad = digerKullanici?.AdSoyad,
                        ProfilResmiUrl = digerKullanici?.ProfilImageUrl,
                        SonMesaj = mesaj.HerkestenSilindiMi ? "Bu mesaj silindi." : mesaj.Mesajimiz,
                        GonderilenTarih = mesaj.GonderilenTarih
                    };
                })
                .ToList();

            return Ok(sonMesajlar);
        }

        [HttpPut("benden_sil/{mesajId}")]
        public async Task<IActionResult> BendenSil(int mesajId)
        {
            var kullaniciID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var mesaj = await _context.Mesaj.FindAsync(mesajId);

            if (mesaj == null)
                return NotFound();

            if (mesaj.GondericiID == kullaniciID)
                mesaj.GondericiSildiMi = true;
            else if (mesaj.AliciID == kullaniciID)
                mesaj.AliciSildiMi = true;
            else
                return Forbid();

            await _context.SaveChangesAsync();
            return NoContent();
        }
        [HttpPut("herkesten_sil/{mesajId}")]
        public async Task<IActionResult> HerkestenSil(int mesajId)
        {
            var kullaniciID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var mesaj = await _context.Mesaj.FindAsync(mesajId);

            if (mesaj == null)
                return NotFound();

            if (mesaj.GondericiID != kullaniciID)
                return Forbid();

            mesaj.HerkestenSilindiMi = true;
            await _context.SaveChangesAsync();
            return NoContent();
        }
        [HttpPost("fotograf_gonder")]
        public async Task<IActionResult> FotografGonder([FromForm] FotografGonderDto dto)
        {
            var gondericiID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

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

            var mesaj = new Mesaj
            {
                GondericiID = gondericiID,
                AliciID = dto.aliciID,
                GonderilenTarih = DateTime.Now,
                Mesajimiz = $"[img]/uploads/{fileName}",
            };

            _context.Mesaj.Add(mesaj);
            await _context.SaveChangesAsync();

            return Ok(new { mesaj.MesajID, mesaj.GonderilenTarih });
        }

        [HttpPost("dosya_gonder")]
        public async Task<IActionResult> DosyaGonder([FromForm] FotografGonderDto dto) // Aynı DTO kullanılabilir
        {
            var gondericiID = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            if (dto.resim == null || dto.resim.Length == 0)
                return BadRequest("Dosya eksik.");

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
            if (!Directory.Exists(uploads))
                Directory.CreateDirectory(uploads);

            var fileName = Guid.NewGuid().ToString() + Path.GetExtension(dto.resim.FileName);
            var filePath = Path.Combine(uploads, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await dto.resim.CopyToAsync(stream);
            }

            var mesaj = new Mesaj
            {
                GondericiID = gondericiID,
                AliciID = dto.aliciID,
                GonderilenTarih = DateTime.Now,
                Mesajimiz = $"[file]/uploads/{fileName}",
            };

            _context.Mesaj.Add(mesaj);
            await _context.SaveChangesAsync();

            return Ok(new { mesaj.MesajID, mesaj.GonderilenTarih });
        }


    }
}