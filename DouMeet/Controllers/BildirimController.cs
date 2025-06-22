using Data;
using Data.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Security.Claims;

namespace DouMeet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BildirimController : ControllerBase
    {
        private readonly DatabaseContext _context;
        private readonly IConfiguration _configuration;
        public BildirimController(DatabaseContext context, EmailService emailService, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }
        [Authorize]
        [HttpGet("arkadas_onay_listesi")]
        public async Task<IActionResult> ArkadasOnayListesi()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı." });
            }
           
            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == int.Parse(userId));
            if (user == null)
            {
                return NotFound(new { Message = "Kullanıcı bulunamadı." });
            }
            var arkadaslistesi = _context.Arkadaslar
            .Where(x => x.ArkadasID == int.Parse(userId)&&x.Durum==2)
            .Include(x => x.Kullanici) 
            .Select(x => new
            {
                x.KullaniciID,
                x.ArkadasID,
                AdSoyad = _context.Kullanici.Where(a => a.KullaniciID == x.KullaniciID).Select(a => a.AdSoyad).FirstOrDefault(),
                ProfilImageUrl = _context.Kullanici.Where(a => a.KullaniciID == x.KullaniciID).Select(a => a.ProfilImageUrl).FirstOrDefault(),
            })
            .ToList();
            return Ok(arkadaslistesi);
        }
        [Authorize]
        [HttpPost("arkadas_kabul_et")]
        public async Task<IActionResult> ArkadasKabulEt([FromBody] int arkadasId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı." });
            }

            if (!int.TryParse(userId, out int parsedUserId))
            {
                return BadRequest(new { Message = "Kullanıcı ID'si geçersiz." });
            }

            var arkadaslik = await _context.Arkadaslar
                .FirstOrDefaultAsync(x => x.KullaniciID == arkadasId && x.ArkadasID == int.Parse(userId));
            if (arkadaslik != null)
            {
                arkadaslik.Durum = 1;
                _context.Arkadaslar.Update(arkadaslik);
            }

            // 2. Diğer taraf için de kayıt oluştur (yoksa)
            var tersKayit = await _context.Arkadaslar
                .FirstOrDefaultAsync(x => x.KullaniciID == int.Parse(userId) && x.ArkadasID == arkadasId);
            if (tersKayit == null)
            {
                var yeniKayit = new Arkadaslar
                {
                    KullaniciID = int.Parse(userId),
                    ArkadasID = arkadasId,
                    EklenmeTarihi = DateTime.Now,
                    Durum = 1
                };
                _context.Arkadaslar.Add(yeniKayit);
            }
            else
            {
                tersKayit.Durum = 1;
                _context.Arkadaslar.Update(tersKayit);
            }
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Arkadaşlık isteği kabul edildi." });
        }
        [Authorize]
        [HttpPost("arkadas_reddet")]
        public async Task<IActionResult> ArkadasReddet([FromBody] int arkadasId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı." });
            }

            if (!int.TryParse(userId, out int parsedUserId))
            {
                return BadRequest(new { Message = "Kullanıcı ID'si geçersiz." });
            }

            var arkadaslik = await _context.Arkadaslar
                .FirstOrDefaultAsync(x => x.KullaniciID == arkadasId && x.ArkadasID == int.Parse(userId));

            if (arkadaslik == null)
            {
                return NotFound(new { Message = "Arkadaşlık isteği bulunamadı." });
            }


            _context.Arkadaslar.Remove(arkadaslik);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Arkadaşlık isteği kabul edildi." });
        }
        [Authorize]
        [HttpGet("arkadas_listesi")]
        public async Task<IActionResult> ArkadasListesi()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı." });
            }

            if (!int.TryParse(userId, out int parsedUserId))
            {
                return BadRequest(new { Message = "Kullanıcı ID'si geçersiz." });
            }

            // ✅ Engellediğin kullanıcıların ID’lerini al
            //var engellenenler = await _context.Engellenenler
            //    .Where(e => e.EngelleyenKullaniciId == parsedUserId)
            //    .Select(e => e.EngellenenKullaniciId)
            //    .ToListAsync();

            // ✅ Arkadaş listesini getirirken engellenenleri hariç tut
           // var arkadaslistesi = await _context.Arkadaslar
            //    .Where(x =>
            //        (x.ArkadasID == parsedUserId||x.KullaniciID==parsedUserId) &&
            //        x.Durum == 1 /*&&*/
            //        //!engellenenler.Contains(x.KullaniciID) // 👈 engellediğin kullanıcıyı filtrele
            //    )
            //    .Include(x => x.Kullanici)
            //    .Select(x => new
            //    {
            //        kullaniciID = x.KullaniciID,
            //        arkadasID = x.ArkadasID,
            //        adSoyad = x.Kullanici.AdSoyad,
            //        profilImageUrl = x.Kullanici.ProfilImageUrl
            //    })
            //    .ToListAsync();

            //return Ok(arkadaslistesi);


                var arkadaslar = await _context.Arkadaslar
    .Where(x => (x.KullaniciID == parsedUserId || x.ArkadasID == parsedUserId) && x.Durum == 1)
    .ToListAsync();

            var kullaniciIds = arkadaslar
                .Select(x => x.KullaniciID == parsedUserId ? x.ArkadasID : x.KullaniciID)
                .Distinct()
                .ToList();

            var arkadasListesi = await _context.Kullanici
                .Where(k => kullaniciIds.Contains(k.KullaniciID))
                .Select(k => new
                {
                    kullaniciID = k.KullaniciID,
                    adSoyad = k.AdSoyad,
                    profilImageUrl = k.ProfilImageUrl
                })
                .ToListAsync();

            return Ok(arkadasListesi);

        }


        [HttpDelete("arkadas_sil/{arkadasId}")]
        public async Task<IActionResult> ArkadasSil(int arkadasId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (userId == null)
                    return Unauthorized(new { Message = "Geçersiz kullanıcı." });

                int parsedUserId = int.Parse(userId);

                // Her iki tarafın kayıtlarını al
                var arkadasliklar = await _context.Arkadaslar
                    .Where(a =>
                        (a.KullaniciID == parsedUserId && a.ArkadasID == arkadasId) ||
                        (a.KullaniciID == arkadasId && a.ArkadasID == parsedUserId))
                    .ToListAsync();

                if (arkadasliklar == null || !arkadasliklar.Any())
                {
                    return NotFound(new
                    {
                        Message = $"Arkadaşlık bulunamadı. KullaniciID={parsedUserId}, ArkadasID={arkadasId}"
                    });
                }

                _context.Arkadaslar.RemoveRange(arkadasliklar);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Arkadaşlık tamamen silindi." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = "Sunucu hatası: " + ex.Message });
            }
        }
    }
}
