using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using System.Data;
using System.Linq;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class PanicService : RpcPanic.RpcPanicBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public PanicService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertPanic
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<PanicResponse> InsertPanic(PanicRequest request, ServerCallContext context)
		{
			try
			{
				#region Panic Stuff

				var userunit = await _db.Units.Where(i => i.User!.UserId == Guid.Parse(request.User)).SingleOrDefaultAsync();
                if (userunit != null)
				{
					var user = await _db.Users.Where(i => i.UserId == Guid.Parse(request.User)).SingleOrDefaultAsync();

					RMS.Utility.Models.Panics.Panic Panic = new RMS.Utility.Models.Panics.Panic()
					{
						PanicId = Guid.NewGuid(),

						ResidenceId = Guid.Parse(request.ResidenceId),
						UnitId = userunit.UnitPrefix + "-" + userunit.UnitFloorNumber + "-" + userunit.UnitNumber,
						Message = user!.FirstName + " Send Panic Alert",
						User = Guid.Parse(request.User),
						DateCreated = DateTime.Now
					};
					_db.Panics.Add(Panic);
					await _db.SaveChangesAsync();
					SendNotification notification = new SendNotification();
					//Push Notification

					var gurdlist = await _db.Users.Where(i => i.Residence!.ResidenceId == Guid.Parse(request.ResidenceId) && i.Role!.Contains(AccountRole.SecurityGuard)).Include(i => i.Residence).ToListAsync();
                    if (gurdlist.Count != 0)
                    {
                        foreach (var item in gurdlist)
                        {
                            if (item.DeviceToken != null)
                            {
                                
                            _ = notification.HitNotification(item.DeviceToken!, user!.FirstName + " Send Panic Alert", userunit.UnitPrefix + "-" + userunit.UnitFloorNumber + "-" + userunit.UnitNumber);
                            }

						}


                    }
                   
					#endregion

					return await Task.FromResult(new PanicResponse
					{
						IsOk = true,
						Response = $"Your Panic Alert Sent to Guard."
					});
				}
				else
				{
					return await Task.FromResult(new PanicResponse
					{
						IsOk = true,
						Response = $"Sorry You don't have Property in the residence"
					});

				}

               

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new PanicResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetAllPanics
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard")]
		public override async Task<PanicsList> GetAllPanics(PanicLookupModel request, ServerCallContext context)
		{
			PanicsList obj = new PanicsList();
			try
			{
				List<PanicRequest> PanicList = new List<PanicRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));					
				}

				var Panics = await _db.Panics.Where(x => x.ResidenceId == residence!.ResidenceId ).OrderByDescending(x=> x.DateCreated).ToListAsync();



				if (Panics.Count != 0)
				{
					foreach (var Panic in Panics)
					{
						var userinfo = await _db.Users.Where(i => i.UserId == Panic.User).FirstOrDefaultAsync();

						PanicRequest PanicRequest = new PanicRequest()
						{
							PanicId = Panic.PanicId.ToString(),
							ResidenceId = Panic.ResidenceId.ToString(),
							UnitId = Panic.UnitId,
							Message = Panic.Message,
							User = userinfo!.FirstName + " "+ userinfo!.LastName!,
							MobileNumber = userinfo!.PhoneNumber,
							DateCreated =  Panic.DateCreated.ToString(),
						}; 
						PanicList.Add(PanicRequest);
					}
					obj.Items.AddRange(PanicList);
					return await Task.FromResult(obj);
				}
				else
				{
					obj.Error = new()
					{
						Message = "No record found",
						Code = Convert.ToInt32(HttpStatusCode.NoContent),
						IsOk = false
					};
					return await Task.FromResult(obj);
				}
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

		#region DeletePanic
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<PanicResponse> DeletePanic(PanicLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Panics.Where(x => x.PanicId == Guid.Parse(request.PanicId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new PanicResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				 

				_db.Panics.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new PanicResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new PanicResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
