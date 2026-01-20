using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class SlotService : RpcSlot.RpcSlotBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public SlotService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
        #endregion

        #region InsertSlot
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SlotResponse> InsertSlot(SlotRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Slots.Where(x => x.SlotName == request.SlotName).FirstOrDefaultAsync();

                if (ifExists == null)
                {
                    #region Slot Stuff

                    var residence = new Residence();
                    var facility = new Facility();

                    if (request.ResidenceId != null)
                    {
                        residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                    }
					if (request.FacilityId != null)
					{
						facility = await _db.Facilitys.FindAsync(Guid.Parse(request.FacilityId));
					}

					Slot Slot = new Slot()
                    {
                        SlotId = Guid.NewGuid(),
                        SlotName = request.SlotName,
                        From = request.From,
                        To = request.To,
                        People = request.People,
                        Status = (Status)request.Status,
                        Residence = residence,
                        Facility = facility,
                        DateCreated = DateTime.Now
                    };

                    _db.Slots.Add(Slot);
                    await _db.SaveChangesAsync();

                    #endregion                    

                    return await Task.FromResult(new SlotResponse
                    {
                        IsOk = true,
                        Response = $"Your Slot added successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new SlotResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Slot Name Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SlotResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateSlot
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<SlotResponse> UpdateSlot(SlotRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Slots.Where(x => x.SlotId == Guid.Parse(request.SlotId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.SlotName != null)
                        ifExists.SlotName = request.SlotName;
                    else ifExists.SlotName = ifExists.SlotName;

                    if (request.From != null)
                        ifExists.From = request.From;
                    else ifExists.From = ifExists.From;

                    if (request.To != null)
                        ifExists.To = request.To;
                    else ifExists.To = ifExists.To;

                    if (request.People != null)
                        ifExists.People = request.People;
                    else ifExists.People = ifExists.People;

                    if ((Status)request.Status != Status.Null)
                        ifExists.Status = (Status)request.Status;
                    else ifExists.Status = ifExists.Status;

                    ifExists.DateModified = DateTime.Now;

                    _db.Slots.Update(ifExists);
                    await _db.SaveChangesAsync();

                    return await Task.FromResult(new SlotResponse
                    {
                        IsOk = true,
                        Response = $"Slot details updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new SlotResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Slot Info.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SlotResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
		#endregion

		#region GetAllSlots
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<SlotsList> GetAllSlotByFacilitieById(SlotFacilityLookupModel request, ServerCallContext context)
		{
			SlotsList obj = new SlotsList();
			try
			{
				List<SlotRequest> SlotsList = new List<SlotRequest>();

				 
				var Slots = await _db.Slots.Where(x => x.Facility!.FacilityId == Guid.Parse(request.FacilityId) && x.Residence!.ResidenceId == Guid.Parse(request.ResidenceId)).Include(i => i.Residence).Include(i => i.Residence).Include(i => i.Facility).ToListAsync();

				if (Slots.Count != 0)
				{
					foreach (var ser in Slots)
					{
						SlotRequest SlotRequest = new SlotRequest()
						{
							SlotId = ser.SlotId.ToString(),
							SlotName = ser.SlotName,
							From = ser.From,
							To = ser.To,
							People = ser.People,
							Status = (StatusModel)ser.Status
						};

						if (ser.Residence != null)
						{
							ResidenceRequest residenceRequest = new ResidenceRequest()
							{
								ResidenceId = ser.Residence.ResidenceId.ToString(),
								ResidenceName = ser.Residence.ResidenceName,
							};
							SlotRequest.Residence = residenceRequest;
						}
						else
						{
							SlotRequest.Residence = null;
						}



						if (ser.Facility != null)
						{
							FacilityRequest facilityRequest = new FacilityRequest()
							{
								FacilityId = ser.Facility.FacilityId.ToString(),
								Name = ser.Facility.Name,
							};
							SlotRequest.Facility = facilityRequest;
						}
						else
						{
							SlotRequest.Residence = null;
						}

						SlotsList.Add(SlotRequest);
					}
					obj.Items.AddRange(SlotsList);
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

		#region GetSlotById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SlotRequest> GetSlotById(SlotLookupModel request, ServerCallContext context)
        {
            try
            {
                SlotRequest Slot = new();
                var ifExists = await _db.Slots.Where(i => i.SlotId == Guid.Parse(request.SlotId)).Include(u => u.Residence).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    Slot.SlotId = ifExists.SlotId.ToString();
                    Slot.SlotName = ifExists.SlotName;
                    Slot.From = ifExists.From;
                    Slot.To = ifExists.To;
                    Slot.People = ifExists.People;
                    Slot.Status = (StatusModel)ifExists.Status;
                    if (ifExists.Residence != null)
                    {
                        ResidenceRequest residenceRequest = new ResidenceRequest()
                        {
                            ResidenceId = ifExists.Residence.ResidenceId.ToString(),
                            ResidenceName = ifExists.Residence.ResidenceName,
                        };
                        Slot.Residence = residenceRequest;
                    }
                    else
                    {
                        Slot.Residence = null;
                    }
                    return await Task.FromResult(Slot);
                }
                else
                {
                    Slot.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(Slot);
                }
            }
            catch (Exception ex)
            {
                SlotRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
        #endregion

        #region GetAllSlots
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User,Technician")]
        public override async Task<SlotsList> GetAllSlots(ResSlotLookupModel request, ServerCallContext context)
        {
            SlotsList obj = new SlotsList();
            try
            {
                List<SlotRequest> SlotsList = new List<SlotRequest>();

                var residence = new Residence();
               

                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }
				 

				var Slots = await _db.Slots.Where(x => x.Residence == residence).Include(r => r.Residence).Include(r => r.Facility).ToListAsync();

                if (Slots.Count != 0)
                {
                    foreach (var ser in Slots)
                    {
                        SlotRequest SlotRequest = new SlotRequest()
                        {
                            SlotId = ser.SlotId.ToString(),
                            SlotName = ser.SlotName,
                            From = ser.From,
                            To = ser.To,
                            People = ser.People,
                            Status = (StatusModel)ser.Status
                        };

                        if (ser.Residence != null)
                        {
                            ResidenceRequest residenceRequest = new ResidenceRequest()
                            {
                                ResidenceId = ser.Residence.ResidenceId.ToString(),
                                ResidenceName = ser.Residence.ResidenceName,
                            };
                            SlotRequest.Residence = residenceRequest;
                        }
                        else
                        {
                            SlotRequest.Residence = null;
                        }



						if (ser.Facility != null)
						{
							FacilityRequest facilityRequest = new FacilityRequest()
							{
								FacilityId = ser.Facility.FacilityId.ToString(),
								Name = ser.Facility.Name,
							};
							SlotRequest.Facility = facilityRequest;
						}
						else
						{
							SlotRequest.Residence = null;
						}

						SlotsList.Add(SlotRequest);
                    }
                    obj.Items.AddRange(SlotsList);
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

        #region DeleteSlot
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SlotResponse> DeleteSlot(SlotLookupModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Slots.Where(x => x.SlotId == Guid.Parse(request.SlotId)).FirstOrDefaultAsync();

                if (ifExists == null)
                    return await Task.FromResult(new SlotResponse()
                    {
                        IsOk = false,
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });

                _db.Slots.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new SlotResponse
                {
                    IsOk = true,
                    Response = $"Slot deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SlotResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

    }
}
