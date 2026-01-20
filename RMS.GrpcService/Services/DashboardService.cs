using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Globalization;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class DashboardService : RpcDashboard.RpcDashboardBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public DashboardService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region SuperAdmindashboard
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<SuperAdminResponse> SuperAdminProvider(Empty request, ServerCallContext context)
		{
			SuperAdminResponse obj = new SuperAdminResponse();
			try
			{
				var residence = await _db.Residences.CountAsync();
				var managemnt = await _db.Managements.CountAsync();
				var building = await _db.Buildings.CountAsync();
				var users = await _db.Users.ToListAsync();
				var userCount = 0;
				if(users.Count() > 0)
				{
					foreach (var item in users)
					{
						foreach (var accRole in item.Role)
						{
							if(accRole == AccountRole.User)
							{
								userCount++;
							}
						}
					}
				}

				var currentDate = DateTime.Now;
				var threeMonthsFromNow = currentDate.AddMonths(3);
				var residences = await _db.Residences.ToListAsync();

				var residenceExpiry = residences
								.Count(residence =>
								{
									if (DateTime.TryParseExact(residence.SubscriptionEnd, "M/d/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime expiryDate))
									{
										return expiryDate >= currentDate && expiryDate <= threeMonthsFromNow;
									}
									return false; // Unable to parse the date, so exclude it from the count
								});

				
				obj.ResidencyCount = residence.ToString();
				obj.ManagementCount = managemnt.ToString();
				obj.BuildingCount = building.ToString();
				obj.UserCount = userCount.ToString();
				obj.ResidencyExpiry = residenceExpiry.ToString();

				return await Task.FromResult(obj);
			}
			catch (Exception ex)
			{
				obj.Error = new()
				{
					Message = ex.Message + " " + ex.InnerException?.Message,
					Code = Convert.ToInt32(HttpStatusCode.InternalServerError),
					IsOk = false
				};
				return await Task.FromResult(obj);
			}
		}
		#endregion

		#region ManagementAdmindashboard
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<ManagementAdminResponse> ManagementAdminProvider(DResidenceLookupModel request, ServerCallContext context)
		{
			ManagementAdminResponse obj = new ManagementAdminResponse();
			try
			{
				var residence = await _db.Residences.Where(x => x.ResidenceId == Guid.Parse(request.ResidenceId)).FirstOrDefaultAsync();

				var building = await _db.Buildings.Where(x=>x.Residence ==residence).CountAsync();
				var user = await _db.Users.Where(x => x.Residence == residence && x.Role!.Contains(AccountRole.User)).CountAsync();
				var complaint = await _db.Complaints.Where(x=> x.Residence == residence && x.Status == Status.Pending).CountAsync();
				var serviceProvider = await _db.SerProviders.Where(x=> x.Residence == residence).CountAsync();

				var facilitycount = await _db.FacilityBookings.Where(x => x.Residence == residence && x.Status == Status.Pending).CountAsync();
				var paymentcount = await _db.Accounts.Where(x => x.Residence == residence && x.VerifiedAdminStatus == AdminpaymentStatus.PaymentRequested).CountAsync();
				var unitcount = await _db.Units.Where(x => x.Building!.Residence == residence && x.UnitStatus == UnitStatus.Requested).CountAsync();
				var taskpendingcount = await _db.Technicians.Where(x => x.Management!.Residence == residence && x.Status == Status.Pending).CountAsync();
				var taskprocesscount = await _db.Technicians.Where(x => x.Management!.Residence == residence && x.Status == Status.Processing).CountAsync();
				 

				obj.BuildingCount = building.ToString();
				obj.UserCount = user.ToString();
				obj.PendingComplaint = complaint.ToString();
				obj.ServiceProviderCount = serviceProvider.ToString(); 
				obj.FacilityCount = facilitycount.ToString();
				obj.PaymentCount = paymentcount.ToString();
				obj.UserUnitCount = unitcount.ToString();
				obj.TaskPendingCount = taskpendingcount.ToString();
				obj.TaskProcessCount = taskprocesscount.ToString();

				return await Task.FromResult(obj);
			}
			catch (Exception ex)
			{
				obj.Error = new()
				{
					Message = ex.Message + " " + ex.InnerException?.Message,
					Code = Convert.ToInt32(HttpStatusCode.InternalServerError),
					IsOk = false
				};
				return await Task.FromResult(obj);
			}
		}
		#endregion

	}
}
