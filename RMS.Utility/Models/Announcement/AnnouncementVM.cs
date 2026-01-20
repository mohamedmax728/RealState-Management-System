using Microsoft.AspNetCore.Http;
using RMS.Utility.Models.Enum;

namespace RMS.Utility.Models
{
	public class AnnouncementVM
	{
		public virtual Guid AnnouncementId { get; set; }
		public virtual List<Guid>? Users { get; set; }
		public virtual List<IFormFile>? AnnouncementDocs { get; set; }
		public virtual Residence? Residence { get; set; }

        public virtual AnnouncementType AnnouncementType { get; set; }
        public virtual string? Title { get; set; }
		public virtual string? Description { get; set; }
		public virtual Guid CreatedByUserId { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }

		public virtual Guid Unit { get; set; }
		public virtual Guid Building { get; set; }

		public virtual string? ListStatus { get; set; }
	}
}
