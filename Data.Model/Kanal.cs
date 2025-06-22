using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class Kanal
    {
        [Key]
        public int KanalID { get; set; }
        public string KanalAdi { get; set; }
        public string? KanalAciklamasi { get; set; }
        public int? KanalTipi { get; set; }
        public string? ResimUrl { get; set; }
        public virtual ICollection<KatildigimizKanallar> KatildigimizKanallar { get; set; } = new List<KatildigimizKanallar>();
        public ICollection<KanalMesaj> Mesajlar { get; set; }

    }
}
