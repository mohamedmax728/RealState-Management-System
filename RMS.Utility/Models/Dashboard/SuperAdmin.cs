using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class SuperAdmin
	{
		public virtual string? ResidencyCount { get; set; }
		public virtual string? ManagementCount { get; set; }
		public virtual string? BuildingCount { get; set; }
		public virtual string? UserCount { get; set; }
		public virtual string? ResidencyExpiry { get; set; }
	}
}
