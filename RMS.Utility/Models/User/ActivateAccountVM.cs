namespace RMS.Utility.Models
{
    public class ActivateAccountVM
    {
        public virtual string? Email { get; set; }
        public virtual string? Otp { get; set; }
        public virtual string? PasswordHash { get; set; }
        public virtual string? ConfirmPasswordHash { get; set; }
    }
}
