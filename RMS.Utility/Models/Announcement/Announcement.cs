using RMS.Utility.Models.Enum;
using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class Announcement
	{
		[Key]
		public virtual Guid AnnouncementId { get; set; }
		public virtual string? Users { get; set; }
		public virtual List<AnnouncementDocs>? AnnouncementDocs { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual AnnouncementType AnnouncementType { get; set; }
		public virtual string? Title { get; set; }
		public virtual string? Description { get; set; }
		public virtual Guid CreatedByUserId { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
