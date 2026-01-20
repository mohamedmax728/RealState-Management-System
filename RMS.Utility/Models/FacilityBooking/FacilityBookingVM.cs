namespace RMS.Utility.Models
{
	public class FacilityBookingVM
	{
		public virtual Guid FacilityBookingId { get; set; }
		public virtual User? User { get; set; }
		public virtual Guid UserId { get; set; }
		public virtual Facility? Facility { get; set; }
		public virtual Guid FacilityId { get; set; }
		public virtual string? Date { get; set; }
		public virtual string? Remark { get; set; }
		public virtual Status Status { get; set; }
		public virtual Status ListStatus { get; set; }
		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
