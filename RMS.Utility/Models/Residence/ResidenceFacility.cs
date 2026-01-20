using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class ResidenceFacility
    {
        [Key]
        public virtual Guid ResidenceFacilityId { get; set; }
        public virtual Facility? Facility { get; set; }
        public virtual Residence? Residence { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
    }
}
