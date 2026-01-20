using System.ComponentModel.DataAnnotations;

namespace RMS.Utility.Models
{
	public class AnnouncementDocs
	{
		[Key]
		public virtual Guid AnnouncementDocId { get; set; }
		public virtual Announcement? Announcement { get; set; }
		public virtual byte[]? File { get; set; }
		public virtual string? FileType { get; set; }
		public virtual string? FileName { get; set; }
	}
}
