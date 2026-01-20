using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using System.Xml.Linq;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class FacilityService : RpcFacility.RpcFacilityBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public FacilityService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
        #endregion

        #region InsertFacility
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<FacilityResponse> InsertFacility(FacilityRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Facilitys.Where(x => x.Name == request.Name).FirstOrDefaultAsync();

                if (ifExists == null)
                {
                    #region Facility Stuff

                    Facility facility = new Facility()
                    {
                        FacilityId = Guid.NewGuid(),
                        Name = request.Name,
                        Description = request.Description,
                        Status = (Status)request.Status,
                        DateCreated = DateTime.Now
                    };

                    _db.Facilitys.Add(facility);
                    await _db.SaveChangesAsync();

                    #endregion                    

                    return await Task.FromResult(new FacilityResponse
                    {
                        IsOk = true,
                        Response = $"Your facility {request.Name} added successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new FacilityResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Facility Name Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new FacilityResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateFacility
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<FacilityResponse> UpdateFacility(FacilityRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Facilitys.Where(x => x.FacilityId == Guid.Parse(request.FacilityId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.Name != null)
                        ifExists.Name = request.Name;
                    else ifExists.Name = ifExists.Name;

                    if (request.Description != null)
                        ifExists.Description = request.Description;
                    else ifExists.Description = ifExists.Description;

                    if ((Status)request.Status != Status.Null)
                        ifExists.Status = (Status)request.Status;
                    else ifExists.Status = ifExists.Status;

                    ifExists.DateModified = DateTime.Now;

                    _db.Facilitys.Update(ifExists);
                    await _db.SaveChangesAsync();

                    return await Task.FromResult(new FacilityResponse
                    {
                        IsOk = true,
                        Response = $"Your Facility {request.Name} profile updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new FacilityResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Facility profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new FacilityResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region GetFacilityById
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<FacilityRequest> GetFacilityById(FacilityLookupModel request, ServerCallContext context)
        {
            try
            {
                FacilityRequest facilityRequest = new();
                var ifExists = await _db.Facilitys.Where(i => i.FacilityId == Guid.Parse(request.FacilityId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    facilityRequest.FacilityId = ifExists.FacilityId.ToString();
                    facilityRequest.Name = ifExists.Name;
                    facilityRequest.Description = ifExists.Description;
                    facilityRequest.Status = (StatusModel)ifExists.Status;
                    return await Task.FromResult(facilityRequest);
                }
                else
                {
                    facilityRequest.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(facilityRequest);
                }
            }
            catch (Exception ex)
            {
                FacilityRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
		#endregion

		#region GetAllFacilities
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<FacilitiesList> GetAllFacilitiesByResidenceById(ResidenceFacilityLookupModel request, ServerCallContext context)
		{
			FacilitiesList obj = new FacilitiesList();
			try
			{
				List<FacilityRequest> facilityList = new List<FacilityRequest>();
				var facilitys = await _db.ResidenceFacilities.Where(i => i.Residence!.ResidenceId == Guid.Parse(request.ResidenceId)).Include(i => i.Facility).ToListAsync();

				if (facilitys.Count != 0)
				{
					foreach (var facility in facilitys)
					{
						FacilityRequest facilityRequest = new FacilityRequest()
						{
							FacilityId = facility!.Facility!.FacilityId.ToString(),
							Name = facility.Facility!.Name,
							Description = facility.Facility!.Description,
							Status = (StatusModel)facility.Facility!.Status,
						};

						facilityList.Add(facilityRequest);
					}
					obj.Items.AddRange(facilityList);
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

		#region GetAllFacilities
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<FacilitiesList> GetAllFacilities(Empty request, ServerCallContext context)
        {
            FacilitiesList obj = new FacilitiesList();
            try
            {
                List<FacilityRequest> facilityList = new List<FacilityRequest>();
                var facilitys = await _db.Facilitys.ToListAsync();

                if (facilitys.Count != 0)
                {
                    foreach (var facility in facilitys)
                    {
                        FacilityRequest facilityRequest = new FacilityRequest()
                        {
                            FacilityId = facility.FacilityId.ToString(),
                            Name = facility.Name,
                            Description = facility.Description,
                            Status = (StatusModel)facility.Status,
                        };

                        facilityList.Add(facilityRequest);
                    }
                    obj.Items.AddRange(facilityList);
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

        #region DeleteFacility
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<FacilityResponse> DeleteFacility(FacilityLookupModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Facilitys.Where(x => x.FacilityId == Guid.Parse(request.FacilityId)).FirstOrDefaultAsync();

                if (ifExists == null)
                    return await Task.FromResult(new FacilityResponse()
                    {
                        IsOk = false,
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });

                _db.Facilitys.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new FacilityResponse
                {
                    IsOk = true,
                    Response = $"Facility deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new FacilityResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion
    }
}
