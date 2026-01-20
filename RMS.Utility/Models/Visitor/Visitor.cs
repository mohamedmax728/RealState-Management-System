using RMS.Utility.Models.Enum;
using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class Visitor
	{
		[Key]
		public virtual Guid VisitorId { get; set; }			
		public virtual Residence? Residence { get; set; }
		public virtual Unit? Unit { get; set; }
		public virtual Building? Building { get; set; }
		public virtual string? Name { get; set; }
		public virtual string? ICNumber { get; set; }
		public virtual PerpouseOfVisit PerpouseOfVisit { get; set; }
		public virtual VisitBy VisitBy { get; set; }
		public virtual string? VehicleNumber { get; set; }
        public virtual bool IsPreVisit { get; set; }
		public virtual User? User { get; set; }
		public virtual Guid ParkingId { get; set; }
		public virtual DateTime? CheckIn { get; set; }
		public virtual bool IsCheckIn { get; set; }
		public virtual DateTime? CheckOut { get; set; }
		public virtual bool IsCheckOut { get; set; }
		public virtual byte[]? File { get; set; }

	}
}
