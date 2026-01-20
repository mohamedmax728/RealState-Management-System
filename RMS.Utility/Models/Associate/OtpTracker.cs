using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class OtpTracker
    {
        [Key]
        public virtual Guid OtpTrackerId { get; set; }
        public virtual User? User { get; set; }
        public virtual Int32 Code { get; set; }
        public virtual string? FromEmail { get; set; }
        public virtual string? ToEmail { get; set; }
        public virtual EmailPurpose Purpose { get; set; }
        public virtual OtpType IsSendBy { get; set; }
        public virtual string? CcList { get; set; }
        public virtual bool IsSend { get; set; }
        public virtual bool IsExpired { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateUpdated { get; set; }
        public virtual string? Error { get; set; }
        public virtual string? Context { get; set; }
    }
}
