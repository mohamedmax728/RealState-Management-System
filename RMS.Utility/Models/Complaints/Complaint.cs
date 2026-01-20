using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class Complaint
	{
		[Key]
		public virtual Guid ComplaintId { get; set; }
		public virtual User? User { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual List<ComplaintDocs>? ComplaintDocs { get; set; }
		public virtual string? Subject { get; set; }
		public virtual string? Message { get; set; }
		public virtual Status Status { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
