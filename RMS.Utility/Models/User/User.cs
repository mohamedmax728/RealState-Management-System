using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class User
	{
		[Key]
		public virtual Guid UserId { get; set; }
		public virtual string? FirstName { get; set; }
		public virtual string? LastName { get; set; }
		public virtual string? DOB { get; set; }
		public virtual string? Email { get; set; }
		public virtual string? PasswordHash { get; set; }
		public virtual string? Occupation { get; set; }
		public virtual Nationality Nationality { get; set; }
		public virtual Gender Gender { get; set; }
		public virtual Status Status { get; set; }
		public virtual List<AccountRole>? Role { get; set; }
		public virtual string? NRIC { get; set; }
		public virtual string? Passport { get; set; }
		public virtual string? PhoneNumber { get; set; }
		public virtual byte[]? ProfilePicture { get; set; }
		public virtual string? CreatedBy { get; set; }
		public virtual string? BankName { get; set; }
		public virtual string? AccountNumber { get; set; }
		public virtual string? AccountHolderName { get; set; }
		public virtual string? RegisteredIP { get; set; }
		public virtual string? RegisteredHostName { get; set; }
		public virtual string? LastLoginIP { get; set; }
		public virtual DateTime LastLogin { get; set; }
		public virtual Int32 IsPasswordFormat { get; set; }
		public virtual DateTime LastPasswordUpdated { get; set; }
		public virtual bool Terms { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
		public virtual Guid ModifiedBy { get; set; }
		public virtual string? ModifiedIP { get; set; }
		public virtual string? ModifiedHostName { get; set; }
		public virtual Int32 ModifiedCount { get; set; }
		public virtual string? ParkingLotNo { get; set; }

		public virtual List<Unit>? Units { get; set; }
		public virtual Residence? Residence { get; set; }

		public virtual string? DeviceToken { get; set; }
	}
}
