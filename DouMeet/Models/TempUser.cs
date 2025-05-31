namespace DouMeet.Models
{
    public class TempUser
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Department { get; set; }
        public string Class { get; set; }
        public string Email { get; set; }
        public string VerificationCode { get; set; }
        public string ProfileImage { get; set; } // Base64 encoded string
    }
}
