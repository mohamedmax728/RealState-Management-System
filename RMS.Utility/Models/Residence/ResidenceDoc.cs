using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class ResidenceDoc
    {
        [Key]
        public virtual Guid ResidenceDocId { get; set; }
        public virtual byte[]? File { get; set; }
        public virtual string? FileType { get; set; }
        public virtual string? FileName { get; set; }

        public virtual Residence? Residence { get; set; }
    }
}
