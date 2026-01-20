using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class DocBannerDocs
	{
		[Key]
		public virtual Guid DocBannerDocsId { get; set; }
		public virtual DocBanner? DocBanner { get; set; }
		public virtual byte[]? File { get; set; }
		public virtual string? FileType { get; set; }
		public virtual string? FileName { get; set; }
	}
}
