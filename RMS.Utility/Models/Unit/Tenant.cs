using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class Tenant
    {
        [Key]
        public virtual Guid TenantId { get; set; }
        public virtual Unit? Unit { get; set; }
        public virtual User? User { get; set; }
        public virtual UnitRole UnitRole { get; set; }
        public virtual DateTime TenantStart { get; set; }
        public virtual DateTime TenantEnd { get; set; }
        public virtual Status Status { get; set; }
    }
}
