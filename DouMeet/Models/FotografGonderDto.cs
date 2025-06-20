using Microsoft.AspNetCore.Http;

namespace DouMeet.Models
{
    public class FotografGonderDto
    {
        public int aliciID { get; set; }
        public IFormFile resim { get; set; }
    }
}
