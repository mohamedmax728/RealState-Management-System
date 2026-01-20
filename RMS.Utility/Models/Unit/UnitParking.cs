using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RMS.Utility.Models
{
	public class UnitParking
	{
		[Key]
		public virtual Guid UnitParkingId { get; set; } 
		public virtual Guid ResidenceId { get; set; }
		public int ParkingNumber { get; set; }
		public string? ParkingName { get; set; }
		public virtual Guid UnitId { get; set; }
		public virtual DateTime CheckInDateTime { get; set; }
		public virtual DateTime CheckOutDateTime { get; set; }
	}
}
