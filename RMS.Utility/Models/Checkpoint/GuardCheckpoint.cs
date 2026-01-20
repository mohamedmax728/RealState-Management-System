using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class GuardCheckpoint
	{
		[Key]
		public virtual Guid GuardCheckpointId { get; set; }
		public virtual Guid CheckpointId { get; set; }
		public virtual Guid ResidenceId { get; set; }		 
		public virtual Guid UserId { get; set; }		 
		public virtual byte[]? Proof { get; set; }
		public virtual byte[]? Proof2 { get; set; }
		public virtual byte[]? Proof3 { get; set; }
		public virtual byte[]? Proof4 { get; set; }
		public virtual bool Status { get; set; }
		public virtual string? Location { get; set; }
		public virtual DateTime CheckDate { get; set; }
		 
	}
}
