using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class FacilityBookingService : RpcFacilityBooking.RpcFacilityBookingBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;


		#endregion

		#region Constructor
		public FacilityBookingService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertFacilityBooking
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<FacilityBookingResponse> InsertFacilityBooking(FacilityBookingRequest request, ServerCallContext context)
		{
			try
			{
                //Check the Logic 
                DateTime BookDate = DateTime.Parse(request.Date);

				//check Duplicte 
				var checkfacilitys = await _db.FacilityBookings.Where(i => i.Facility!.FacilityId == Guid.Parse(request.FacilityId) && i.Date == BookDate.Date.ToString() && i.User!.UserId == Guid.Parse(request.UserId)).Include(i => i.Facility).Include(i => i.User).SingleOrDefaultAsync();

				if (checkfacilitys != null)
                {
					return await Task.FromResult(new FacilityBookingResponse
					{
						IsOk = true,
						Response = $"Sorry You Already Booked this Slot"
					});
				}
                

                var facilityslot = await _db.Slots.Where(i => i.SlotId == Guid.Parse(request.SlotId)).SingleOrDefaultAsync();
                var facilitys  = await _db.FacilityBookings.Where(i => i.Facility!.FacilityId == Guid.Parse(request.FacilityId) && i.DateCreated.Date == BookDate.Date ).Include(i => i.Facility).CountAsync();

                if (facilitys < int.Parse(facilityslot!.People!) )
                {

                    #region FacilityBooking Stuff

                    var user = new User();
                    var residence = new Residence();
                    var facility = new Facility();
                    var slot = new Slot();

                    if (request.UserId != null && request.UserId != "" && request.ResidenceId != null && request.ResidenceId != "" && request.FacilityId != null && request.FacilityId != "" && request.SlotId != "")
                    {
                        user = await _db.Users.FindAsync(Guid.Parse(request.UserId));
                        residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                        facility = await _db.Facilitys.FindAsync(Guid.Parse(request.FacilityId));
                        slot = await _db.Slots.FindAsync(Guid.Parse(request.SlotId));
                    }

                    FacilityBooking facilityBooking = new FacilityBooking()
                    {
                        FacilityBookingId = Guid.NewGuid(),
                        User = user,
                        Residence = residence,
                        Facility = facility,
                        Slot = slot,
                        Date = DateTime.Parse(request.Date).ToString(),
                        Remark = request.Remark,
                        Status = (Status)request.Status,
                        DateCreated = DateTime.Now
                    };

                    _db.FacilityBookings.Add(facilityBooking);
                    await _db.SaveChangesAsync();

                    #endregion

                    return await Task.FromResult(new FacilityBookingResponse
                    {
                        IsOk = true,
                        Response = $"Facility Request successfully done And Please wait for Admin Approval."
                    });
                }
				else
				{
                    return await Task.FromResult(new FacilityBookingResponse
                    {
                        IsOk = true,
                        Response = $"Sorry Slot Already Full."
                    });
                }


			}
			catch (Exception ex)
			{
				return await Task.FromResult(new FacilityBookingResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateFacilityBooking
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<FacilityBookingResponse> UpdateFacilityBooking(FacilityBookingRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.FacilityBookings.Where(x => x.FacilityBookingId == Guid.Parse(request.FacilityBookingId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					ifExists.DateModified = DateTime.Now;

					_db.FacilityBookings.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new FacilityBookingResponse
					{
						IsOk = true,
						Response = $"Facility updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new FacilityBookingResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating FacilityBooking record.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new FacilityBookingResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region StatusUpdateFacilityBooking
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<FacilityBookingResponse> StatusUpdateFacilityBooking(FacilityBookingRequest request, ServerCallContext context)
		{
			try
			{
				SendNotification notification = new SendNotification();
				var ifExists = await _db.FacilityBookings.Where(x => x.FacilityBookingId == Guid.Parse(request.FacilityBookingId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					ifExists.DateModified = DateTime.Now;

					_db.FacilityBookings.Update(ifExists);
					await _db.SaveChangesAsync();
					//Send Notification

					var user = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();
					_ = notification.HitNotification(user!.DeviceToken!, "FacilityBooking Status", "Your FacilityBooking Status is " + (Status)request.Status);

					return await Task.FromResult(new FacilityBookingResponse
					{
						IsOk = true,
						Response = $"Facility updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new FacilityBookingResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating FacilityBooking record.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new FacilityBookingResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetFacilityBookingById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<FacilityBookingRequest> GetFacilityBookingById(FacilityBookingLookupModel request, ServerCallContext context)
		{
			try
			{
				FacilityBookingRequest facilityBookingRequest = new();
				var ifExists = await _db.FacilityBookings.Where(i => i.FacilityBookingId == Guid.Parse(request.FacilityBookingId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					facilityBookingRequest.FacilityBookingId = ifExists.FacilityBookingId.ToString();
					facilityBookingRequest.Date = ifExists.Date;
					facilityBookingRequest.Remark = ifExists.Remark;
					facilityBookingRequest.Status = (StatusModel)ifExists.Status;
					return await Task.FromResult(facilityBookingRequest);
				}
				else
				{
					facilityBookingRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(facilityBookingRequest);
				}
			}
			catch (Exception ex)
			{
				FacilityBookingRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetAllFacilityBookings
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<FacilityBookingsList> GetAllFacilityBookings(ResidenceFacilityBookingLookupModel request, ServerCallContext context)
		{
			FacilityBookingsList obj = new FacilityBookingsList();
			try
			{
				List<FacilityBookingRequest> FacilityBookingList = new List<FacilityBookingRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var facilityBookings = await _db.FacilityBookings.Where(x => x.Residence == residence && x.Status ==(Status)request.Status).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();

				if (facilityBookings.Count != 0)
				{
					foreach (var facilityBooking in facilityBookings)
					{
						FacilityBookingRequest facilityBookingRequest = new FacilityBookingRequest()
						{
							FacilityBookingId = facilityBooking.FacilityBookingId.ToString(),
							Date = facilityBooking.Date,
							Remark = facilityBooking.Remark,
							Status = (StatusModel)facilityBooking.Status,
							User = new UserRequest()
							{
								FirstName = facilityBooking.User?.FirstName,
								LastName = facilityBooking.User?.LastName,
								NRIC = facilityBooking.User?.NRIC,
								Passport = facilityBooking.User?.Passport,
								Email = facilityBooking.User?.Email,
							},
							Facility = new FacilityRequest()
							{
								Name = facilityBooking.Facility?.Name
							},
							 
							Slot = new SlotRequest()
							{
								From = facilityBooking.Slot!.From,
								To = facilityBooking.Slot.To,
								SlotName = facilityBooking.Slot.SlotName,
								DateCreated = facilityBooking.Slot.DateCreated.ToString(),
								DateModified = facilityBooking.Slot.DateModified.ToString(),
							}

						};

						FacilityBookingList.Add(facilityBookingRequest);
					}
					obj.Items.AddRange(FacilityBookingList);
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

		#region GetAllFacilityBookings
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<FacilityBookingsList>	GetAllFillterFacilityBookings(FacilityBookingRequest request, ServerCallContext context)
		{
			FacilityBookingsList obj = new FacilityBookingsList();
			try
			{
				List<FacilityBookingRequest> FacilityBookingList = new List<FacilityBookingRequest>();
				DateTime FromDate = DateTime.Parse(request.DateCreated);
				DateTime ToDate = DateTime.Parse(request.DateModified);

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}
				
				var facilityBookings  = new List<FacilityBooking>();

				facilityBookings = await _db.FacilityBookings.Where(x => x.Residence == residence && x.Status == (Status)request.Status && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();


				if (request.UserId != Guid.Empty.ToString())
                {

					facilityBookings = await _db.FacilityBookings.Where(x => x.Residence == residence && x.User!.UserId == Guid.Parse(request.UserId) && x.Status == (Status)request.Status && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();

				}
				if (request.FacilityId != Guid.Empty.ToString())
				{

					facilityBookings = await _db.FacilityBookings.Where(x => x.Residence == residence && x.Facility!.FacilityId == Guid.Parse(request.FacilityId) && x.Status == (Status)request.Status && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();

				}
				if (request.FacilityId != Guid.Empty.ToString() && request.UserId != Guid.Empty.ToString())
				{

					facilityBookings = await _db.FacilityBookings.Where(x => x.Residence == residence && x.User!.UserId == Guid.Parse(request.UserId) && x.Facility!.FacilityId == Guid.Parse(request.FacilityId) && x.Status == (Status)request.Status && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();

				}
               

                if (facilityBookings.Count != 0)
				{
					foreach (var facilityBooking in facilityBookings)
					{
						FacilityBookingRequest facilityBookingRequest = new FacilityBookingRequest()
						{
							FacilityBookingId = facilityBooking.FacilityBookingId.ToString(),
							Date = facilityBooking.Date,
							Remark = facilityBooking.Remark,
							Status = (StatusModel)facilityBooking.Status,
							User = new UserRequest()
							{
								FirstName = facilityBooking.User?.FirstName,
								LastName = facilityBooking.User?.LastName,
								NRIC = facilityBooking.User?.NRIC,
								Passport = facilityBooking.User?.Passport,
								Email = facilityBooking.User?.Email,
							},
							Facility = new FacilityRequest()
							{
								Name = facilityBooking.Facility?.Name
							},

							Slot = new SlotRequest()
							{
								From = facilityBooking.Slot!.From,
								To = facilityBooking.Slot.To,
								SlotName = facilityBooking.Slot.SlotName,
								DateCreated = facilityBooking.Slot.DateCreated.ToString(),
								DateModified = facilityBooking.Slot.DateModified.ToString(),
							}

						};

						FacilityBookingList.Add(facilityBookingRequest);
					}
					obj.Items.AddRange(FacilityBookingList);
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

		#region GetUserFacilityBookingById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<FacilityBookingsList> GetUserFacilityBookingById(UserFacilityBookingLookupModel request, ServerCallContext context)
		{
			FacilityBookingsList obj = new FacilityBookingsList();
			try
			{
				List<FacilityBookingRequest> FacilityBookingList = new List<FacilityBookingRequest>();

				 

				var facilityBookings = await _db.FacilityBookings.Where(x => x.User!.UserId == Guid.Parse(request.UserId)).Include(i => i.Slot).Include(i => i.Facility).OrderByDescending(i => i.DateCreated).ToListAsync();

				if (facilityBookings.Count != 0)
				{
					foreach (var facilityBooking in facilityBookings)
					{
						FacilityBookingRequest facilityBookingRequest = new FacilityBookingRequest()
						{
							FacilityBookingId = facilityBooking.FacilityBookingId.ToString(),
							Date = facilityBooking.Date,
							Remark = facilityBooking.Remark,
							Status = (StatusModel)facilityBooking.Status,
							User = new UserRequest()
							{
								FirstName = facilityBooking.User?.FirstName,
								LastName = facilityBooking.User?.LastName,
								NRIC = facilityBooking.User?.NRIC,
								Passport = facilityBooking.User?.Passport,
								Email = facilityBooking.User?.Email,
							},
							Facility = new FacilityRequest()
							{
								Name = facilityBooking.Facility?.Name
							},
							Slot = new SlotRequest()
							{
								From = facilityBooking.Slot!.From,
								To = facilityBooking.Slot.To,
								SlotName = facilityBooking.Slot.SlotName,
							}
							
						};

						FacilityBookingList.Add(facilityBookingRequest);
					}
					obj.Items.AddRange(FacilityBookingList);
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

		#region DeleteFacilityBooking
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<FacilityBookingResponse> DeleteFacilityBooking(FacilityBookingLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.FacilityBookings.Where(x => x.FacilityBookingId == Guid.Parse(request.FacilityBookingId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new FacilityBookingResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				_db.FacilityBookings.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new FacilityBookingResponse
				{
					IsOk = true,
					Response = $"Facility deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new FacilityBookingResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

	}
}
