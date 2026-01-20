using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class Facility
    {

        [Key]
        public virtual Guid FacilityId { get; set; }
        public virtual string? Name { get; set; }
        public virtual string? Description { get; set; }
        public virtual Status Status { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }

    }
}
