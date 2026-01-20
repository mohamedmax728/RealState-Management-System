using Microsoft.AspNetCore.Http;
using RMS.Utility.Models.Enum;

namespace RMS.Utility.Models
{
	public class AccountsVM
	{
		public virtual Guid AccountsId { get; set; }
		public virtual Guid UserId { get; set; }
		public virtual Guid CreatedByUserId { get; set; }
		public virtual User? User { get; set; }
		public virtual Unit? Unit { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual string? FeeTitle { get; set; }
		public virtual double Fees { get; set; }
		public virtual string? Description { get; set; }
		public virtual PaymentStatus PaymentStatus { get; set; }
		public virtual Bill PaymentFor { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
		public virtual string? Repeat { get; set; }
		public virtual string? SendDate { get; set; }
		public virtual Guid? UnitId { get; set; }
		public bool IsClose { get; set; }
		public virtual IFormFile? PaymentProof { get; set; }
		public bool VerifiedByAdmin { get; set; }
		public PaymentBy PaymentBy { get; set; }
		public AdminpaymentStatus VerifiedAdminStatus { get; set; }
		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }
		public virtual List<Guid>? Users { get; set; }
	}
}
