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
        public async Task<ActionResult<IEnumerable<Mesaj>>> MesajlariListele()
        {
            var kullaniciID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var messages = _context.Mesaj
   .Where(x =>
       (x.GondericiID == int.Parse(kullaniciID) || x.AliciID == int.Parse(kullaniciID)))
   
   .Select(x => new
   {
       x.AliciID,
       x.MesajID,
       x.Mesajimiz,
       x.GonderilenTarih,
       x.GondericiID,
   })
   .ToList();

            if (messages == null || !messages.Any())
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
               GondericiID=int.Parse(kullaniciID),
               AliciID=mesaj.AliciID,
               GonderilenTarih=DateTime.Now,
               Mesajimiz=mesaj.Mesajimiz,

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
                .Where(m => m.GondericiID == kullaniciID || m.AliciID == kullaniciID)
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
                        Tip=1,
                        KullaniciID = digerKullanici?.KullaniciID,
                        AdSoyad = digerKullanici?.AdSoyad,
                        ProfilResmiUrl = digerKullanici?.ProfilImageUrl,
                        SonMesaj = mesaj.Mesajimiz,
                        GonderilenTarih = mesaj.GonderilenTarih
                    };
                })
                .ToList();

            return Ok(sonMesajlar);
        }

    }
}