using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data.Model
{
    public class Engellenenler
    {
        public int Id { get; set; }

        public int EngelleyenKullaniciId { get; set; }
        public int EngellenenKullaniciId { get; set; }
        public DateTime EngellemeTarihi { get; set; }


        public Kullanici EngellenenKullanici { get; set; }  // <-- bu gerekli

        public Kullanici EngelleyenKullanici { get; set; }  // (opsiyonel ama tavsiye edilir)
    }

}
