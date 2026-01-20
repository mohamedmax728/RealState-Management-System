using Microsoft.AspNetCore.Http;

namespace RMS.Utility.Models
{
    public class ResidenceVM
    {
        public virtual Guid ResidenceId { get; set; }
        public virtual ResidenceType ResidenceType { get; set; }
        public virtual string? ResidenceName { get; set; }
        public virtual string? PhoneNumber { get; set; }
        public virtual string? OfficeNumber { get; set; }
        public virtual string? EmailAddress { get; set; }
        public virtual string? Address1 { get; set; }
        public virtual string? Address2 { get; set; }
        public virtual string? City { get; set; }
        public virtual StateList State { get; set; }
        public virtual Int32 ZipCode { get; set; }
        public virtual string? Country { get; set; }
        public virtual string? Description { get; set; }
        public virtual Status Status { get; set; }
        public virtual double Price { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
        public virtual List<IFormFile>? ResidenceDocs { get; set; }
        public virtual string? FileType { get; set; }
        public virtual string? FileName { get; set; }

        public virtual List<Guid>? Facilities { get; set; }
        public virtual List<ResFacilityVM>? ResFacilityVM { get; set; }
        public virtual List<Guid>? Buildings { get; set; }
        public virtual List<ResBuildingVM>? ResBuildingVM { get; set; }
        public virtual Guid Management { get; set; }
        public virtual string? ManagementName { get; set; }

		public virtual string? SubscriptionStart { get; set; }
		public virtual string? SubscriptionEnd { get; set; }
		public virtual int? Parkingcount { get; set; }
		public virtual int Residencecount { get; set; }
	}

    public class ResFacilityVM
    {
        public virtual Guid FacilityId { get; set; }
        public virtual string? FacilityName { get; set; }
        public virtual Status Status { get; set; }
    }

    public class ResBuildingVM
    {
        public virtual Guid BuildingId { get; set; }
        public virtual string? BuildingName { get; set; }
        public virtual Status Status { get; set; }
    }
}
