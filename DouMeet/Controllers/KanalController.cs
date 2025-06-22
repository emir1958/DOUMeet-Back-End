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
        [HttpPost("leave/{channelId}")]
        public async Task<IActionResult> LeaveChannel(int channelId)
        {
            try
            {
                var kullaniciID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (kullaniciID == null)
                {
                    return Unauthorized(new { Message = "Kullanıcı kimliği bulunamadı." });
                }

                var userId = int.Parse(kullaniciID);

                // Kullanıcının bu kanala katılıp katılmadığını kontrol et
                var userInChannel = await _context.KatildigimizKanallar
                    .FirstOrDefaultAsync(k => k.KanalID == channelId && k.KullaniciID == userId);

                if (userInChannel == null)
                {
                    return NotFound(new { Message = "Bu kanala katılmadığınız için çıkamazsınız." });
                }

                // Kanal bilgilerini getir (log için)
                var channel = await _context.Kanal
                    .FirstOrDefaultAsync(k => k.KanalID == channelId);

                if (channel == null)
                {
                    return NotFound(new { Message = "Kanal bulunamadı." });
                }

                // Kullanıcıyı kanaldan çıkar
                _context.KatildigimizKanallar.Remove(userInChannel);
                await _context.SaveChangesAsync();

                // Başarı loglaması
                Console.WriteLine($"Kullanıcı {userId} '{channel.KanalAdi}' kanalından çıktı.");

                var channelTypeName = channel.KanalTipi == 1 ? "gruptan" : "kulüpten";
                return Ok(new
                {
                    Message = $"'{channel.KanalAdi}' {channelTypeName} başarıyla çıktınız."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Kanaldan çıkma hatası: {ex.Message}");
                return StatusCode(500, new
                {
                    Message = "Kanaldan çıkma işlemi sırasında bir hata oluştu."
                });
            }
        }
        [Authorize]
        [HttpGet("getChannelDetails/{channelId}")]
        public async Task<IActionResult> GetChannelDetails(int channelId)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var userInChannel = await _context.KatildigimizKanallar
                    .AnyAsync(k => k.KanalID == channelId && k.KullaniciID == userId);

                if (!userInChannel)
                {
                    return StatusCode(403, new { Message = "Bu kanalın bilgilerine erişim yetkiniz yok." });
                }

                var channel = await _context.Kanal
                    .FirstOrDefaultAsync(k => k.KanalID == channelId);

                if (channel == null)
                {
                    return NotFound(new { Message = "Kanal bulunamadı." });
                }

                var channelMembers = await _context.KatildigimizKanallar
                    .Where(k => k.KanalID == channelId)
                    .Include(k => k.Kullanicis)
                    .Select(k => new
                    {
                        userId = k.KullaniciID,
                        fullName = k.Kullanicis.AdSoyad,
                        email = k.Kullanicis.Email,
                        profileImageUrl = string.IsNullOrEmpty(k.Kullanicis.ProfilImageUrl)
                            ? "http://10.0.2.2:7171/uploads/No_image.jpg"
                            : k.Kullanicis.ProfilImageUrl,
                        joinDate = k.Tarih
                    })
                    .OrderBy(u => u.fullName)
                    .ToListAsync();

                var channelDetails = new
                {
                    channelId = channel.KanalID,
                    channelName = channel.KanalAdi,
                    channelDescription = channel.KanalAciklamasi ?? "Açıklama bulunmuyor",
                    channelType = channel.KanalTipi,
                    imageUrl = string.IsNullOrEmpty(channel.ResimUrl)
                        ? "http://10.0.2.2:7171/uploads/No_image.jpg"
                        : channel.ResimUrl,
                    memberCount = channelMembers.Count,
                    members = channelMembers
                };

                return Ok(channelDetails);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Kanal detayları getirme hatası: {ex.Message}");
                return StatusCode(500, new
                {
                    Message = "Kanal bilgileri alınırken bir hata oluştu."
                });
            }
        }
    }
}
