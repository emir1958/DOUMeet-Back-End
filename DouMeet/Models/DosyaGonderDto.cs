using Microsoft.AspNetCore.Http;

namespace DouMeet.Models
{
    public class DosyaGonderDto
    {
        public int kanalId { get; set; }
        public IFormFile dosya { get; set; }
    }

}
