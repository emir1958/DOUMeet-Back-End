using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class KatildigimizKanallar
    {
        [Key]
        public int ID { get; set; }
        [Required]
        public int KanalID { get; set; }
        [Required]
        public int KullaniciID { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;

        public virtual Kanal Kanals { get; set; }
        public virtual Kullanici Kullanicis { get; set; }


    }
}
