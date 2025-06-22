using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Data;
using Data.Model;
using System;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using DouMeet.Models;
using DouMeet.Helpers;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using Newtonsoft.Json;
using BCrypt.Net;
using System.Security.Cryptography;
namespace DouMeet.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KullaniciController : ControllerBase
    {
        private readonly DatabaseContext _context;
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;


        public KullaniciController(DatabaseContext context, EmailService emailService,IConfiguration configuration)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
        }
        private static string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }
        [HttpPost("register_step_one")]
        public async Task<IActionResult> RegisterStepOne(RegisterStepOneModel model)
        {
            var file = model.ProfileImage;
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");

            // Klasör yoksa oluştur
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            string fileName;
            string filePath;

            if (file != null)
            {
                fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
                filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }
            }
            else
            {
                fileName = "No_image.jpg"; 
                filePath = Path.Combine(Directory.GetCurrentDirectory(),"Media", fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    return BadRequest("Varsayılan resim dosyası bulunamadı.");
                }
            }

            var GeciciKullanici = new GeciciKullanici
            {
                AdSoyad = model.FullName,
                Bolum = model.Department,
                Sinif = model.Class,
                ProfilImageUrl = $"https://10.0.2.2:7171/uploads/{fileName}",
            };

            _context.GeciciKullanici.Add(GeciciKullanici);
            await _context.SaveChangesAsync();

            return Ok(new { tempUserId = GeciciKullanici.Id, Message = "İlk adım tamamlandı, lütfen diğer bilgileri girin." });
        }
        [Authorize]
        [HttpGet("kullanicilarilistele")]
        public IActionResult KullaniciListesi()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var kullanicilar = _context.Kullanici.Where(x=>x.KullaniciID!=int.Parse(userId)).ToList();
            return Ok(kullanicilar);
        }
        [Authorize]
        [HttpGet("onerilen-kullanicilar")]
        public async Task<IActionResult> OnerilenKullanicilar()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı" });
            }

            var currentUser = await _context.Kullanici
                .Include(u => u.Arkadaslars)
                .FirstOrDefaultAsync(u => u.KullaniciID == userId);

            if (currentUser == null || string.IsNullOrWhiteSpace(currentUser.Bolum))
            {
                return NotFound(new { Message = "Kullanıcı bulunamadı veya bölümü eksik" });
            }

            var currentUserBolum = currentUser.Bolum.Trim().ToLower(); // Bölüm karşılaştırma için normalize edildi
            var arkadasIdler = currentUser.Arkadaslars.Select(a => a.ArkadasID).ToList();

            var onerilenKullanicilar = await _context.Kullanici
                .Include(u => u.Arkadaslars)
                .Where(u =>
                    u.KullaniciID != userId &&
                    !arkadasIdler.Contains(u.KullaniciID) &&
                    u.Bolum != null &&
                    u.Bolum.Trim().ToLower() == currentUserBolum // Dinamik bölüm karşılaştırması
                )
                .Select(u => new
                {
                    u.KullaniciID,
                    u.AdSoyad,
                    u.ProfilImageUrl,
                    OrtakArkadasSayisi = u.Arkadaslars.Count(a => arkadasIdler.Contains(a.ArkadasID))
                })
                .OrderByDescending(x => x.OrtakArkadasSayisi)
                .ToListAsync();

            return Ok(onerilenKullanicilar);
        }

        [HttpPost("register_step_two")]
        public async Task<IActionResult> RegisterStepTwo(RegisterStepTwoModel model)
        {
            var fullEmail = model.Email + "@dogus.edu.tr";
            // Model doğrulama
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var geciciKullanici = await _context.GeciciKullanici.FirstOrDefaultAsync(t => t.Id == model.TempUserId);
            if (geciciKullanici == null)
            {
                return BadRequest(new { Message = "Geçersiz kullanıcı." });
            }

            var emailAdresVarMi = await _context.GeciciKullanici.AnyAsync(x => x.Email == fullEmail);
            if (emailAdresVarMi)
            {
                return BadRequest(new { Message = "Bu e-posta adresine ait bir kayıt zaten mevcut." });
            }
            var emailAdresVarMi2 = await _context.Kullanici.AnyAsync(x => x.Email == fullEmail);

            if (emailAdresVarMi2)
            {
                return BadRequest(new { Message = "Bu e-posta adresine ait bir kayıt zaten mevcut." });
            }

            var verificationCode = GenerateVerificationCode(4);

            geciciKullanici.Email = fullEmail;
            geciciKullanici.Sifre = HashPassword(model.Password); 
            geciciKullanici.DogrulamaKodu = verificationCode;

            await _context.SaveChangesAsync();

            var fullEmail2 = model.Email + "@dogus.edu.tr";
            try
            {
                var subject = "Kayıt Doğrulama Kodu";
                var body = $"Doğrulama kodunuz: {verificationCode}";
                await _emailService.SendEmailAsync(fullEmail2, subject, body);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"E-posta gönderim hatası: {ex.Message}");
                return StatusCode(500, "E-posta gönderimi sırasında bir hata oluştu.");
            }

            return Ok(new { Message = "Ek bilgiler kaydedildi ve doğrulama kodu gönderildi." });
        }


        public static string GenerateVerificationCode(int length)
        {
            var random = new Random();
            const string digits = "0123456789";
            return new string(Enumerable.Repeat(digits, length)
              .Select(s => s[random.Next(s.Length)]).ToArray());
        }
        [HttpPost("otp_tekrar_gonder")]
        public async Task<IActionResult> OtpTekrarGonder(DogrulamaKoduModel model)
        {
           
            var user = await _context.GeciciKullanici.FirstOrDefaultAsync(t => t.Email == model.Email);
            if (user == null)
            {
                return BadRequest(new { Message = "Geçersiz kullanıcı." });
            }

            var verificationCode = GenerateVerificationCode(4);
            user.DogrulamaKodu = verificationCode;
            await _context.SaveChangesAsync();

            try
            {
                var subject = "Kayıt Doğrulama Kodu";
                var body = $"Doğrulama kodunuz: {verificationCode}";
                await _emailService.SendEmailAsync(model.Email, subject, body);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"E-posta gönderim hatası: {ex.Message}");
                return StatusCode(500, "E-posta gönderimi sırasında bir hata oluştu.");
            }
         

            return Ok(new { Message = "Kayıt işlemi tamamlandı!" });

        }
        [HttpPost("verify_otp")]
        public async Task<IActionResult> OtpDogrulama(DogrulamaKoduModel model)
        
        {
            var fullEmail = model.Email + "@dogus.edu.tr";
            var tempUser = await _context.GeciciKullanici.FirstOrDefaultAsync(t => t.Email == fullEmail && t.DogrulamaKodu == model.OtpCode);
            if (tempUser == null)
            {
                return BadRequest(new { Message = "Geçersiz doğrulama kodu." });
            }

            // Kullanıcı bilgilerini kalıcı veri tabanına kaydedin
            var kullanici = new Kullanici
            {
                AdSoyad = tempUser.AdSoyad,
                Bolum = tempUser.Bolum,
                Sinif = tempUser.Sinif,
                Email = tempUser.Email,
                Sifre = tempUser.Sifre,
                ProfilImageUrl = tempUser.ProfilImageUrl,
                DogrulamaKodu=model.OtpCode,
            };
            _context.Kullanici.Add(kullanici);
            await _context.SaveChangesAsync();

            // Geçici kullanıcıyı silin
            _context.GeciciKullanici.Remove(tempUser);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Kayıt işlemi tamamlandı!" });
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest loginRequest)
        {
            string email = loginRequest.Email + "@dogus.edu.tr";
            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.Email == email);

            //if (user == null || !BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.Sifre))
            //{
            //    return Unauthorized(new { Message = "Email veya Şifre Hatalı" });
            //}



            if (user == null)
            {
                return Unauthorized(new { Message = "Email veya Şifre Hatalı" });
            }

            try
            {
                // JWT token oluştur
                var token = GenerateJwtToken(user);

                var response = new
                {
                    Message = "Giriş Başarılı!",
                    Token = token,
                    UserId = user.KullaniciID,
                    Email = user.Email,
                };

                // Yanıtı loglama
                Console.WriteLine($"Login response: {JsonConvert.SerializeObject(response)}");

                return Ok(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating token: {ex.Message}");
                return StatusCode(500, new { Message = "Token oluşturma sırasında bir hata oluştu." });
            }
        }

        private string GenerateJwtToken(Kullanici user)
        {
            var key = _configuration["JwtSettings:Key"];
            var issuer = _configuration["JwtSettings:Issuer"];
            var audience = _configuration["JwtSettings:Audience"];

            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
            {
                throw new ArgumentNullException("JWT ayarları eksik");
            }

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
        new Claim(ClaimTypes.NameIdentifier, user.KullaniciID.ToString()),
        new Claim(ClaimTypes.Email, user.Email)
    };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            BlacklistService _blacklistService = new BlacklistService();
            try
            {
                // İstekten gelen JWT token'ı alın (Authorization başlığından).
                var token = Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

                if (string.IsNullOrEmpty(token))
                {
                    return Unauthorized(new { Message = "Geçersiz token" });
                }

                // Eğer JWT token blacklist sisteminiz varsa, token'ı blacklist'e ekleyebilirsiniz
                await _blacklistService.AddTokenToBlacklist(token); // Token'ı blacklist'e ekleyin

                // Eğer session kullanıyorsanız, session'u temizleyebilirsiniz.
                HttpContext.Session.Clear(); // Oturum verilerini temizle

                // Başarılı yanıt döndürülür.
                return Ok(new { Message = "Oturum başarıyla kapatıldı." });
            }
            catch (Exception ex)
            {
                // Hata durumunda loglama yapılır
                Console.WriteLine($"Logout error: {ex.Message}");
                return StatusCode(500, new { Message = "Oturum kapatma sırasında bir hata oluştu." });
            }
        }

        [Authorize] // Önce bu attribute'u ekliyoruz - token kontrolü için
        [HttpGet("getProfile")]
        public async Task<IActionResult> GetProfile()
        {
            // Token'dan kullanıcı ID'sini al
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                return Unauthorized(new { Message = "Geçersiz kullanıcı." });
            }

            var kullaniciId = int.Parse(userId);

            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == kullaniciId);
            if (user == null)
            {
                return NotFound(new { Message = "Kullanıcı bulunamadı." });
            }
        https://10.0.2.2:7171/api/Kullanici/GetProfile
            var userProfile = new
            {
                FullName = $"{user.AdSoyad}",
                Email = user.Email,
                ProfileImageUrl = string.IsNullOrEmpty(user.ProfilImageUrl) ? "Media/No_image.jpg" : user.ProfilImageUrl
            };

            // Profil bilgilerini logla
            Console.WriteLine($"UserProfile: {JsonConvert.SerializeObject(userProfile)}");

            return Ok(userProfile);
        }

        [Authorize]
        [HttpPost("updateUserProfile")]
        public async Task<IActionResult> UpdateUserProfile([FromBody] UpdateProfileModel updateModel)
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == userId);
                if (user == null)
                {
                    return NotFound(new { Message = "Kullanıcı bulunamadı." });
                }

                // Sadece mevcut alanları güncelle
                if (!string.IsNullOrEmpty(updateModel.AdSoyad))
                    user.AdSoyad = updateModel.AdSoyad;

                if (!string.IsNullOrEmpty(updateModel.Bolum))
                    user.Bolum = updateModel.Bolum;

                if (!string.IsNullOrEmpty(updateModel.Sinif))
                    user.Sinif = updateModel.Sinif;

                if (!string.IsNullOrEmpty(updateModel.Email))
                    user.Email = updateModel.Email;

                if (!string.IsNullOrEmpty(updateModel.ProfilImageUrl))
                    user.ProfilImageUrl = updateModel.ProfilImageUrl;

                user.Aciklama = updateModel.Aciklama;

                await _context.SaveChangesAsync();

                return Ok(new { Message = "Profil başarıyla güncellendi." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = "Profil güncellenirken hata oluştu: " + ex.Message });
            }
        }

        [HttpGet("getUserProfile/{userId}")]
        public async Task<IActionResult> GetUserProfile(int userId)
        {
            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == userId);
            if (user == null)
            {
                return NotFound(new { Message = "Kullanıcı bulunamadı." });
            }

            var userProfile = new
            {
                fullName = $"{user.AdSoyad}",
                email = user.Email,
                profileImageUrl = string.IsNullOrEmpty(user.ProfilImageUrl) ? "http://10.0.2.2:7171/uploads/No_image.jpg" : user.ProfilImageUrl,
                id = user.KullaniciID
            };

            return Ok(userProfile);
        }
        [HttpGet("getUserProfile")]
        public async Task<IActionResult> GetUserProfile()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == userId);
            if (user == null)
            {
                return NotFound(new { Message = "Kullanıcı bulunamadı." });
            }

            var userProfile = new
            {
                fullName = user.AdSoyad,
                bolum = user.Bolum,
                sinif = user.Sinif,
                aciklama = user.Aciklama,
                email = user.Email,
                profileImageUrl = string.IsNullOrEmpty(user.ProfilImageUrl)
                    ? "http://10.0.2.2:7171/uploads/No_image.jpg"
                    : user.ProfilImageUrl,
                id = user.KullaniciID
            };

            return Ok(userProfile);
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<Kullanici>> KullaniciyiBul(int id)
        {
            var user = await _context.Kullanici.Include(u => u.Arkadaslars).FirstOrDefaultAsync(u => u.KullaniciID == id);
            if (user == null)
            {
                return NotFound();
            }
            return user;
        }
        [HttpPost("arkadas_ekle")]
        public async Task<IActionResult> ArkadasEkle([FromBody] int friendId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var friend = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == friendId);
            if (friend == null)
                return NotFound("Kullanıcı bulunamadı.");

            var existing = await _context.Arkadaslar.FirstOrDefaultAsync(x =>
                x.KullaniciID == int.Parse(userId) && x.ArkadasID == friendId);

            if (existing != null)
                return BadRequest("Zaten istek gönderilmiş veya arkadaşsınız.");

            var arkadas = new Arkadaslar
            {
                KullaniciID = int.Parse(userId),
                ArkadasID = friendId,
                EklenmeTarihi = DateTime.Now,
                Durum = 2, // istek gönderildi
            };

            _context.Arkadaslar.Add(arkadas);
            await _context.SaveChangesAsync();

            return Ok("Arkadaşlık isteği gönderildi.");
        }

        [Authorize]
        [HttpDelete("arkadasSil")]
        public async Task<IActionResult> ArkadasSil(int arkadasId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;


            if (!int.TryParse(userId, out int kullaniciId))
                return BadRequest(new { Message = "Kullanıcı ID hatalı." });

            var arkadaslik = await _context.Arkadaslar
                .FirstOrDefaultAsync(a => a.KullaniciID == kullaniciId && a.ArkadasID == arkadasId);

            if (arkadaslik == null)
                return NotFound(new { Message = "Arkadaşlık bulunamadı." });

            _context.Arkadaslar.Remove(arkadaslik);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Arkadaş silindi." });
        }


        [Authorize]
        [HttpPost("hesap-sil-dogrulama-kodu-gonder")]
        public async Task<IActionResult> HesapSilDogrulamaKoduGonder([FromBody] HesapSilModel model)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Unauthorized();

            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == int.Parse(userId));
            if (user == null) return NotFound();

            // E-posta adresini "@dogus.edu.tr" ile tamamla
            string fullEmail = model.Email.Trim() + "@dogus.edu.tr";

            if (user.Email != fullEmail || !BCrypt.Net.BCrypt.Verify(model.Password, user.Sifre))
            {
                return BadRequest(new { Message = "Email veya şifre hatalı" });
            }


            var verificationCode = GenerateVerificationCode(4);
            user.HesapSilDogrulamaKodu = verificationCode;
            await _context.SaveChangesAsync();

            try
            {
                var subject = "Hesap Silme Doğrulama Kodu";
                var body = $"Hesabınızı silmek için doğrulama kodunuz: {verificationCode}";
                await _emailService.SendEmailAsync(fullEmail, subject, body);
            }
            catch (Exception)
            {
                return StatusCode(500, new { Message = "Doğrulama kodu gönderilemedi" });
            }

            return Ok(new { Message = "Doğrulama kodu gönderildi" });
        }


        [Authorize]
        [HttpPost("hesap-sil")]
        public async Task<IActionResult> HesapSil([FromBody] HesapSilDogrulamaModel model)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null) return Unauthorized();

            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == int.Parse(userId));
            if (user == null) return NotFound();

            if (user.HesapSilDogrulamaKodu != model.DogrulamaKodu)
            {
                return BadRequest(new { Message = "Geçersiz doğrulama kodu" });
            }

            _context.Kullanici.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Hesap başarıyla silindi" });
        }

        [HttpPost("sifremiUnuttum")]
        public async Task<IActionResult> SifremiUnuttum([FromBody] Models.ForgotPasswordRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
                return BadRequest(new { Message = "Email alanı boş olamaz." });

            string fullEmail = model.Email + "@dogus.edu.tr";
            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.Email == fullEmail);

            if (user == null)
                return NotFound(new { Message = "Bu e-posta ile kayıtlı kullanıcı bulunamadı." });

            // Kod üret ve kaydet
            var resetCode = GenerateVerificationCode(4);
            user.SifreSifirlamaKodu = resetCode;

            try
            {
                await _context.SaveChangesAsync();

                var subject = "Şifre Sıfırlama Kodu";
                var body = $"Şifrenizi sıfırlamak için aşağıdaki kodu kullanabilirsiniz:\n\nKod: {resetCode}";
                await _emailService.SendEmailAsync(fullEmail, subject, body);

                return Ok(new { Message = "Şifre sıfırlama kodu e-posta adresinize gönderildi." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Hata (Şifre sıfırlama): {ex.Message}");
                return StatusCode(500, new { Message = "İşlem sırasında hata oluştu." });
            }
        }

        [HttpPost("kodDogrula")]
        public async Task<IActionResult> KodDogrula([FromBody] KodDogrulaModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Code))
                return BadRequest(new { Message = "Email veya kod boş olamaz." });

            string fullEmail = model.Email + "@dogus.edu.tr";
            var user = await _context.Kullanici.FirstOrDefaultAsync(u =>
                u.Email == fullEmail && u.SifreSifirlamaKodu == model.Code);

            if (user == null)
                return BadRequest(new { Message = "Kod veya e-posta geçersiz." });

            return Ok(new { Message = "Kod doğrulandı." });
        }


        [HttpPost("sifreSifirla")]
        public async Task<IActionResult> SifreSifirla([FromBody] ResetPasswordModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) ||
                string.IsNullOrWhiteSpace(model.Code) ||
                string.IsNullOrWhiteSpace(model.NewPassword))
            {
                return BadRequest(new { Message = "Lütfen tüm alanları doldurun." });
            }

            string fullEmail = model.Email + "@dogus.edu.tr";
            var user = await _context.Kullanici.FirstOrDefaultAsync(u =>
                u.Email == fullEmail && u.SifreSifirlamaKodu == model.Code);

            if (user == null)
                return BadRequest(new { Message = "Kod doğrulama başarısız." });
            if (BCrypt.Net.BCrypt.Verify(model.NewPassword, user.Sifre))
            {
                return BadRequest(new { Message = "Yeni şifreniz eski şifrenizle aynı olamaz." });
            }


            try
            {
                user.Sifre = HashPassword(model.NewPassword);
                user.SifreSifirlamaKodu = null;
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Şifreniz başarıyla sıfırlandı." });
            }
            catch (Exception ex)
            {

                return StatusCode(500, new { Message = "Şifre güncellenemedi.", Hata = ex.Message });
            }
        }
        [HttpPost("sifreSifirlamaKoduTekrarGonder")]
        public async Task<IActionResult> SifreSifirlamaKoduTekrarGonder([FromBody] ResetPasswordModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
                return BadRequest(new { Message = "Email alanı boş olamaz." });

            string fullEmail = model.Email + "@dogus.edu.tr";
            var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.Email == fullEmail);

            if (user == null)
                return NotFound(new { Message = "Bu e-posta ile kayıtlı kullanıcı bulunamadı." });

            var resetCode = GenerateVerificationCode(4);
            user.SifreSifirlamaKodu = resetCode;

            try
            {
                await _context.SaveChangesAsync();

                var subject = "Yeni Şifre Sıfırlama Kodu";
                var body = $"Yeni şifre sıfırlama kodunuz: {resetCode}";
                await _emailService.SendEmailAsync(fullEmail, subject, body);

                return Ok(new { Message = "Yeni şifre sıfırlama kodu e-posta adresinize gönderildi." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Kod tekrar gönderim hatası: {ex.Message}");
                return StatusCode(500, new { Message = "Kod gönderilirken bir hata oluştu." });
            }
        }
     //   [Authorize]
     //   [HttpPost("engelle")]
     //   public async Task<IActionResult> Engelle([FromBody] int engellenecekKullaniciId)
     //   {
     //       var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
     //       if (userId == null)
     //           return Unauthorized();

     //       int currentUserId = int.Parse(userId);

     //       if (currentUserId == engellenecekKullaniciId)
     //           return BadRequest(new { Message = "Kendinizi engelleyemezsiniz." });

     //       var hedefKullanici = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == engellenecekKullaniciId);
     //       if (hedefKullanici == null)
     //           return NotFound(new { Message = "Engellenmek istenen kullanıcı bulunamadı." });

     //       var zatenEngellenmis = await _context.Engellenenler
     //           .AnyAsync(e => e.EngelleyenKullaniciId == currentUserId && e.EngellenenKullaniciId == engellenecekKullaniciId);
     //       if (zatenEngellenmis)
     //           return BadRequest(new { Message = "Bu kullanıcı zaten engellenmiş." });

     //       // Arkadaşlık varsa sil
     //       var arkadaslik = await _context.Arkadaslar
     //.FirstOrDefaultAsync(a =>
     //    (a.KullaniciID == currentUserId && a.ArkadasID == engellenecekKullaniciId) ||
     //    (a.KullaniciID == engellenecekKullaniciId && a.ArkadasID == currentUserId));


     //       if (arkadaslik != null)
     //       {
     //           _context.Arkadaslar.Remove(arkadaslik);
     //       }

     //       // Engelleme işlemi
     //       var engelleme = new Engellenenler
     //       {
     //           EngelleyenKullaniciId = currentUserId,
     //           EngellenenKullaniciId = engellenecekKullaniciId,
     //           EngellemeTarihi = DateTime.UtcNow
     //       };

     //       _context.Engellenenler.Add(engelleme);
     //       await _context.SaveChangesAsync();

     //       return Ok(new { Message = "Kullanıcı başarıyla engellendi." });
     //   }

     //   [Authorize]
     //   [HttpPost("engeli-kaldir")]
     //   public async Task<IActionResult> EngeliKaldir([FromBody] int engellenenKullaniciId)
     //   {
     //       var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
     //       if (userId == null)
     //           return Unauthorized();

     //       int currentUserId = int.Parse(userId);

     //       var engelKaydi = await _context.Engellenenler
     //           .FirstOrDefaultAsync(e => e.EngelleyenKullaniciId == currentUserId && e.EngellenenKullaniciId == engellenenKullaniciId);

     //       if (engelKaydi == null)
     //       {
     //           return NotFound(new { Message = "Bu kullanıcı engellenmemiş." });
     //       }

     //       _context.Engellenenler.Remove(engelKaydi);
     //       await _context.SaveChangesAsync();

     //       return Ok(new { Message = "Kullanıcının engeli kaldırıldı." });
     //   }

     //   [Authorize]
     //   [HttpGet("engellenenler")]
     //   public async Task<IActionResult> EngellenenleriGetir()
     //   {
     //       var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
     //       if (userId == null)
     //           return Unauthorized();

     //       int currentUserId = int.Parse(userId);

     //       var engellenenler = await _context.Engellenenler
     //           .Include(e => e.EngellenenKullanici)
     //           .Where(e => e.EngelleyenKullaniciId == currentUserId)
     //           .Select(e => new
     //           {
     //               e.EngellenenKullanici.KullaniciID,
     //               e.EngellenenKullanici.AdSoyad,
     //               e.EngellenenKullanici.ProfilImageUrl
     //           })
     //           .ToListAsync();

     //       return Ok(engellenenler);
     //   }
        [Authorize]
        [HttpPost("sifreDegistir")]
        public async Task<IActionResult> SifreDegistir([FromBody] SifreGuncelleModel sifreGuncelleModel)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray()
                        );

                    return BadRequest(new
                    {
                        Message = "Girilen bilgilerde hatalar var.",
                        errors = errors
                    });
                }

                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var user = await _context.Kullanici.FirstOrDefaultAsync(u => u.KullaniciID == userId);
                if (user == null)
                {
                    return NotFound(new { Message = "Kullanıcı hesabı bulunamadı. Lütfen tekrar giriş yapın." });
                }

                if (string.IsNullOrEmpty(sifreGuncelleModel.CurrentPassword))
                {
                    return BadRequest(new { Message = "Mevcut şifre alanı boş olamaz." });
                }

                if (user.Sifre != sifreGuncelleModel.CurrentPassword)
                {
                    return BadRequest(new { Message = "Girdiğiniz mevcut şifre yanlış. Lütfen doğru şifrenizi girin." });
                }

                if (string.IsNullOrEmpty(sifreGuncelleModel.NewPassword))
                {
                    return BadRequest(new { Message = "Yeni şifre alanı boş olamaz." });
                }

                if (sifreGuncelleModel.NewPassword.Length < 6)
                {
                    return BadRequest(new { Message = "Yeni şifre en az 6 karakter olmalıdır." });
                }

                if (sifreGuncelleModel.NewPassword != sifreGuncelleModel.ConfirmPassword)
                {
                    return BadRequest(new { Message = "Yeni şifre ve şifre onayı eşleşmiyor." });
                }

                if (sifreGuncelleModel.CurrentPassword == sifreGuncelleModel.NewPassword)
                {
                    return BadRequest(new { Message = "Yeni şifre mevcut şifre ile aynı olamaz. Farklı bir şifre seçin." });
                }

                user.Sifre = sifreGuncelleModel.NewPassword;
                await _context.SaveChangesAsync();

                Console.WriteLine($"Kullanıcı {userId} şifresini başarıyla değiştirdi.");

                return Ok(new { Message = "Şifreniz başarıyla değiştirildi." });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Şifre değiştirme hatası: {ex.Message}");

                return StatusCode(500, new
                {
                    Message = "Şifre değiştirme işlemi sırasında bir sistem hatası oluştu. Lütfen daha sonra tekrar deneyin."
                });
            }
        }
    }
}
