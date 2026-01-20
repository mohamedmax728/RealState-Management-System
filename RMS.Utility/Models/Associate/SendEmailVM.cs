namespace RMS.Utility.Models
{
    public class SendEmailVM
    {
        public virtual string? Name { get; set; }
        public virtual Guid UserId { get; set; }
        public virtual Int32 Otp { get; set; }
        public virtual string? Email { get; set; }
        public virtual EmailPurpose Purpose { get; set; }
        public virtual OtpType Type { get; set; }
        public virtual string? Template { get; set; }
        public virtual string? Handlebars { get; set; }
    }
}
