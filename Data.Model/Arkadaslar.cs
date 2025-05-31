using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class Arkadaslar
    {
        [Key]
        public int ID { get; set; }
        [Required]
        public int KullaniciID { get; set; }
        [Required]
        public int ArkadasID { get; set; }
        [Required]
        public int Durum { get; set; }
        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

        public virtual Kullanici Kullanici { get; set; }

    }
}
