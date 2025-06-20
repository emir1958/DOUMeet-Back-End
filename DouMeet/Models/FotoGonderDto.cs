using Microsoft.AspNetCore.Http;

namespace DouMeet.Models
{
    public class FotoGonderDto
    {
        public int kanalId { get; set; }
        public IFormFile resim { get; set; }
    }
}
