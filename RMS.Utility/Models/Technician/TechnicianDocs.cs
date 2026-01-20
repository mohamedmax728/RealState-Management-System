using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class TechnicianDocs
	{
		[Key]
		public virtual Guid TechnicianDocId { get; set; }
		public virtual Technician? Technician { get; set; }
		public virtual byte[]? File { get; set; }
		public virtual string? FileType { get; set; }
		public virtual string? FileName { get; set; }
	}
}
