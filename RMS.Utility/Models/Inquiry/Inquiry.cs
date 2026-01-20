using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models.Inquiry
{
    public class Inquiry
    {
        [Key]
        public virtual Guid InquiryId { get; set; }
        public virtual Guid ResidenceId { get; set; }
        public virtual string? Question { get; set; }
        public virtual string? Answer { get; set; }
        public virtual Status Status { get; set; }
        public virtual DateTime DateCreated { get; set; }
        public virtual DateTime DateModified { get; set; }
    }
}
