using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
    public class CheckpointVM
    {
        public virtual Guid CheckpointId { get; set; }
        public virtual Residence? Residence { get; set; }
        public virtual string? Title { get; set; }
        public virtual int NumberOfCheckpoint { get; set; }
        public virtual string? Description { get; set; }
        public virtual IFormFile? File { get; set; }
        public virtual Status Status { get; set; }
		public virtual Guid GuardUserId { get; set; }
		public virtual Guid CheckponitId { get; set; }	 
		public virtual DateTime FromDate { get; set; }
		public virtual DateTime ToDate { get; set; }
		public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
    }
}
