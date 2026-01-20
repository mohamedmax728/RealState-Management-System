using Microsoft.AspNetCore.Http;

namespace RMS.Utility.Models
{
	public class ComplaintVM
	{
		public virtual Guid ComplaintId { get; set; }
		public virtual User? User { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual List<IFormFile>? ComplaintDocs { get; set; }
		public virtual string? Subject { get; set; }
		public virtual string? Message { get; set; }
		public virtual Status Status { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }

		public virtual Guid Unit { get; set; }
		public virtual Guid Building { get; set; }
		public virtual Status ListStatus { get; set; }
	}
}
