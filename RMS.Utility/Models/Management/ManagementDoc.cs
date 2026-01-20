using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class ManagementDoc
    {
        [Key]
        public virtual Guid ManagementDocId { get; set; }
        public virtual byte[]? File { get; set; }
        public virtual string? FileType { get; set; }
        public virtual string? FileName { get; set; }

        public virtual Management? Management { get; set; }
    }
}
