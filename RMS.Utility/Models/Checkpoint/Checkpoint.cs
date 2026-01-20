using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
    public class Checkpoint
    {
        [Key]
        public virtual Guid CheckpointId { get; set; }
        public virtual Residence? Residence { get; set; }
        public virtual string? Title { get; set; }
        public virtual string? Description { get; set; }
        public virtual byte[]? File { get; set; }
        public virtual Status Status { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
    }
}
