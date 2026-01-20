namespace RMS.Utility.Models
{
    public class BuildingVM
    {
        public virtual Guid BuildingId { get; set; }
        public virtual string? BuildingName { get; set; }
        public virtual string? BuildingPrefix { get; set; }
        public virtual Int32 TotalFloor { get; set; }
        public virtual Int32 UnitPerFloor { get; set; }
        public virtual string? Description { get; set; }
        public virtual bool IsUnitCreated { get; set; }
        public virtual Status Status { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
        public virtual string? ResidenceName { get; set; }
    }
}
