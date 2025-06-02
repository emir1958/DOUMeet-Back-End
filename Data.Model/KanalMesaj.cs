using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Data.Model
{
    public class KanalMesaj
    {
        [Key]
        public int KanalMesajID { get; set; }

        [Required]
        public int KanalId { get; set; }

        [Required]
        public int GonderenId { get; set; }

        [Required]
        public string Icerik { get; set; }

        public DateTime GonderilmeZamani { get; set; } = DateTime.Now;

        // Navigation Properties
        [ForeignKey("GonderenId")]
        public Kullanici Gonderen { get; set; }

        [ForeignKey("KanalId")]
        public Kanal Kanal { get; set; }
    }
}
