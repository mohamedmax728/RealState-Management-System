using Microsoft.AspNetCore.Http;

namespace RMS.Utility.Models
{
	public class DocBannerVM
	{
		public virtual Guid DocBannerId { get; set; }
		public virtual string? Title { get; set; }
		public virtual string? Description { get; set; }
		public virtual DocBannerType DocBannerType { get; set; }
		public virtual List<IFormFile>? DocBannerDocs { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
