using System.ComponentModel.DataAnnotations;

namespace DouMeet.Models
{
    public class UpdateProfileModel
    {
        public string? AdSoyad { get; set; }
        public string? Bolum { get; set; }
        public string? Sinif { get; set; }
        public string? Aciklama { get; set; }
        public string? Email { get; set; }
        public string? ProfilImageUrl { get; set; }
    }
}