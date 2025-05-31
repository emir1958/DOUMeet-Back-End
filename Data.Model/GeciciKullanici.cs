using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class GeciciKullanici
    {
        public int Id { get; set; }
        public string? AdSoyad { get; set; }
        public string? Bolum { get; set; }
        public string? Sinif { get; set; }
        public string? Email { get; set; }
        public string? ProfilImageUrl { get; set; }
        public string? Sifre { get; set; }
        public string? DogrulamaKodu { get; set; }
    }
}
