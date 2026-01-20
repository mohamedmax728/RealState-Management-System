using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class Residence
    {
        [Key]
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
        public virtual string? SubscriptionStart { get; set; }
        public virtual string? SubscriptionEnd { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }

        public virtual List<ResidenceDoc>? ResidenceDocs { get; set; }
        public virtual List<Management>? Managements { get; set; }
        public virtual List<Building>? Buildings { get; set; }
        public virtual List<ResidenceFacility>? ResidenceFacilities { get; set; }
    }
}
