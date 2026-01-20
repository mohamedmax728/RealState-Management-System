namespace RMS.Utility.Models
{
    public class ResetPasswordVM
    {
        public virtual string? Token { get; set; }
        public virtual string? PasswordHash { get; set; }
        public virtual string? ConfirmPassword { get; set; }
    }
}
