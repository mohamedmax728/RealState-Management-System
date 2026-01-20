using Microsoft.AspNetCore.Http;
using RMS.Utility.Models.Enum;

namespace RMS.Utility.Models
{
	public class TechnicianVM
	{
		public virtual Guid TechnicianId { get; set; }
		public virtual string? TechnicianUserId { get; set; }
		public virtual string? TechnicianName { get; set; }
		public virtual string? ManagementId { get; set; }
		public virtual string? JobTitle { get; set; }
		public virtual string? Description { get; set; }
		public virtual Priorities Priorities { get; set; }
		public virtual List<IFormFile>? TechnicianDocs { get; set; }
		public virtual List<Byte[]>? Docs { get; set; }
		public virtual IFormFile? Proof { get; set; }
		public virtual string? Remark { get; set; }
		public virtual bool isViewed { get; set; }
		public virtual Status TechStatus { get; set; }
		public virtual DateTime FromDate{ get; set; }
		public virtual DateTime ToDate { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
