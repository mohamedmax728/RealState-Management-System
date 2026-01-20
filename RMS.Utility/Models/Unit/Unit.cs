using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
    public class Unit
    {
        [Key]
        public virtual Guid UnitId { get; set; }
        public virtual string? UnitPrefix { get; set; }
        public virtual string? UnitFloorNumber { get; set; }
        public virtual string? UnitNumber { get; set; }
        public virtual bool IsPrimary { get; set; }
        public virtual UnitRole UnitRole { get; set; }
        public virtual UnitFurnishType UnitFurnishType { get; set; }
        public virtual UnitType UnitType { get; set; }
        public virtual DateTime LeaseFrom { get; set; }
        public virtual DateTime LeaseTo { get; set; }
        public virtual double UnitPrice { get; set; }
        public virtual Int32 NumberOfBedRoom { get; set; }
        public virtual Int32 NumberOfBathroom { get; set; }
        public virtual string? Description { get; set; }
        public virtual UnitStatus UnitStatus { get; set; }
        public virtual DateTime UnitSoldDate { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
        public virtual Building? Building { get; set; }
        public virtual User? User { get; set; }
        public virtual List<UnitDoc>? UnitDocs { get; set; }
		public virtual UnitRole UnitTenantRole { get; set; }
		public virtual Guid? Tenant { get; set; }
		public virtual bool TenantActive { get; set; }
	}
}
