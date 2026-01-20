using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class ComplaintDocs
	{
		[Key]
		public virtual Guid ComplaintDocId { get; set; }
		public virtual Complaint? Complaint { get; set; }
		public virtual byte[]? File { get; set; }
		public virtual string? FileType { get; set; }
		public virtual string? FileName { get; set; }
	}
}
