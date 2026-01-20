using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
    public class SerProviderVM
    {
		public virtual Guid SerProviderId { get; set; }
		public virtual Residence? Residence { get; set; }
		public virtual string? CompanyName { get; set; }
		public virtual string? Description { get; set; }
		public virtual string? PhoneNumber { get; set; }
		public virtual string? Price { get; set; }
		public virtual string? Natureofbusiness { get; set; }
		public virtual string? Link { get; set; }
		public virtual IFormFile? Logo { get; set; }
		public virtual Status Status { get; set; }
		public virtual DateTime DateCreated { get; set; }
		public virtual DateTime DateModified { get; set; }
	}
}
