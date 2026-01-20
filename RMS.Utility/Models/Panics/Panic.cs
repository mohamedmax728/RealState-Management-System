using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models.Panics
{
	public class Panic
	{
		[Key]
        public Guid PanicId { get; set; }
		public virtual Guid ResidenceId { get; set; }
		public virtual string? UnitId { get; set; }
        public Guid User { get; set; }

		public virtual string? Message { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

	}
}
