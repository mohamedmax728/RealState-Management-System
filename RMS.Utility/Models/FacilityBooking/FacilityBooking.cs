using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class FacilityBooking
	{
		[Key]
		public virtual Guid FacilityBookingId { get; set; }
		public virtual User? User { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual Facility? Facility { get; set; }
		public virtual Slot? Slot { get; set; }
		public virtual string? Date { get; set; }
		public virtual string? Remark { get; set; }
		public virtual Status Status { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
