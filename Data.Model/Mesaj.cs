using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class Mesaj
    {
        [Key]
        public int MesajID { get; set;}
        [Required]
        public string Mesajimiz { get; set; }
        [Required]
        public int GondericiID { get; set; }
        [Required]
        public int AliciID { get; set; }
        [Required]
        public DateTime GonderilenTarih { get; set; } = DateTime.Now;
        public bool GondericiSildiMi { get; set; } = false;
        public bool AliciSildiMi { get; set; } = false;
        public bool HerkestenSilindiMi { get; set; } = false;



    }
}
