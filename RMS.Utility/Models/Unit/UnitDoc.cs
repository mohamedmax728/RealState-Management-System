using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class UnitDoc
    {
        [Key]
        public virtual Guid UnitDocId { get; set; }
        public virtual byte[]? File { get; set; }
        public virtual string? FileType { get; set; }
        public virtual string? FileName { get; set; }

        public virtual Unit? Unit { get; set; }
    }
}
