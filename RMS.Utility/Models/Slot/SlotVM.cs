using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class SlotVM
	{
		public virtual Guid SlotId { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual Guid Facility { get; set; }
		public virtual string? SlotName { get; set; }
		public virtual string? From { get; set; }
		public virtual string? To { get; set; }
		public virtual string? People { get; set; }
		public virtual Status Status { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
