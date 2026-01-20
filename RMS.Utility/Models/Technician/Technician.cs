using RMS.Utility.Models.Enum;
using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class Technician
	{
		[Key]
		public virtual Guid TechnicianId { get; set; }
		public virtual User? TechnicianUser { get; set; }
		public virtual Management? Management { get; set; }
		public virtual List<TechnicianDocs>? TechnicianDocs { get; set; }
		public virtual string? JobTitle { get; set; }
		public virtual string? Description { get; set; }
		public virtual Priorities Priorities { get; set; }
		public virtual Status Status { get; set; }
		public virtual Byte[]? Proof { get; set; }
		public virtual string? Remark { get; set; }
		public virtual bool isViewed { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

	}
}
