using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class Kullanici
    {
        [Key]
        public int KullaniciID { get; set; }
        public string? AdSoyad { get; set; }
        public string? Bolum { get; set; }
        public string? Email { get; set; }
        public string? Sinif { get; set; }
        public string? ProfilImageUrl { get; set; }
        public string? DogrulamaKodu { get; set; }
        public long? OkulNumarasi { get; set; }
        public string? Sifre { get; set; }
        public string? HesapSilDogrulamaKodu { get; set; }
        public string? SifreSifirlamaKodu { get; set; }
        public string? Aciklama { get; set; }
        public virtual ICollection<Arkadaslar> Arkadaslars { get; set; }
        public virtual ICollection<KatildigimizKanallar> KatildigimizKanallars { get; set; }
        public virtual ICollection<Mesaj> Mesajs { get; set; }

    }
}
