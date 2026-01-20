namespace RMS.Utility.Models
{
	public class VisitorVM
	{
		public virtual Guid VisitorId { get; set; }
		public virtual User? User { get; set; }
		public virtual Guid UserId { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual Guid ResidenceId { get; set; }
		public virtual string? Name { get; set; }
		public virtual string? Phonenumber { get; set; }
		public virtual string? VehicleNumber { get; set; }
		public virtual DateTime VisitDate { get; set; }
		public virtual DateTime CheckIn { get; set; }
		public virtual DateTime CheckOut { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }

		public virtual Guid Unit { get; set; }
		public virtual Guid Building { get; set; }

		public virtual string? ListStatus { get; set; }
	}
}
