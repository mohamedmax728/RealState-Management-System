using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class Management
    {
        [Key]
        public virtual Guid ManagementId { get; set; }
        public virtual string? Name { get; set; }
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
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }

        public virtual List<ManagementDoc>? ManagementDocs { get; set; }
        public virtual Residence? Residence { get; set; }
    }
}
