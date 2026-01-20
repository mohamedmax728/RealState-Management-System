using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class ManagementAdmin
	{
		public virtual string? BuildingCount { get; set; }
		public virtual string? UserCount { get; set; }
		public virtual string? PendingComplaint { get; set; }
		public virtual string? PendingBill { get; set; }
		public virtual string? ServiceProviderCount { get; set; }

	}
}
