using System.ComponentModel.DataAnnotations;

namespace DouMeet.Models
{
    public class SifreGuncelleModel
    {
        [Required(ErrorMessage = "Mevcut şifre gereklidir.")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "Yeni şifre gereklidir.")]
        [MinLength(6, ErrorMessage = "Yeni şifre en az 6 karakter olmalıdır.")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Şifre onayı gereklidir.")]
        [Compare("NewPassword", ErrorMessage = "Yeni şifre ve onayı eşleşmiyor.")]
        public string ConfirmPassword { get; set; }
    }
}
