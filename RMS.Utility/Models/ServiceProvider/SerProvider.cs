using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class SerProvider
    {
        [Key]
        public virtual Guid SerProviderId { get; set; }
        public virtual Residence? Residence { get; set; }
        public virtual string? CompanyName { get; set; }
        public virtual string? Description { get; set; }
        public virtual string? PhoneNumber { get; set; }
        public virtual string? Price { get; set; }
        public virtual string? Natureofbusiness{ get; set; }
        public virtual string? Link { get; set; }
		public virtual byte[]? Logo { get; set; }
        public virtual Status Status { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
    }
}
