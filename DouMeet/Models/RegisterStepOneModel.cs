using System.ComponentModel.DataAnnotations;

namespace DouMeet.Models
{
    public class RegisterStepOneModel
    {
        [Required]
        public string FullName { get; set; }

        [Required]
        public string Department { get; set; }

        [Required]
        public string Class { get; set; }

        public IFormFile? ProfileImage { get; set; }

    }

    public class RegisterStepTwoModel
    {
        public int TempUserId { get; set; }
        [Required]
        [RegularExpression(@"^\d{12}$", ErrorMessage = "Geçerli bir okul numarası giriniz.")]
        public string Email { get; set; } // Kullanıcının sadece okul numarasını girdiği alan
        [Required]
        public string Password { get; set; } 
    }
}
