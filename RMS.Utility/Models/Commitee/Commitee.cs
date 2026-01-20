using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models.Commitee
{
	public class Commitee
	{
		[Key]
        public virtual Guid CommiteeId { get; set; }
		public virtual Guid ResidenceId { get; set; }
		public virtual string? Name { get; set; }
        public virtual string? Unit { get; set; }
        public virtual string? Position { get; set; }
        public virtual string? ContactNumber { get; set; }		 
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }

	}
}
