using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class BuildingService : RpcBuilding.RpcBuildingBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public BuildingService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
        #endregion

        #region InsertBuilding
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<BuildingResponse> InsertBuilding(BuildingRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Buildings.Where(x => x.BuildingName == request.BuildingName).FirstOrDefaultAsync();

                if (ifExists == null)
                {
                    #region Building Stuff

                    Building Building = new Building()
                    {
                        BuildingId = Guid.NewGuid(),
                        BuildingName = request.BuildingName,
                        BuildingPrefix = request.BuildingPrefix,
                        TotalFloor = request.TotalFloor,
                        UnitPerFloor = request.UnitPerFloor,
                        Description = request.Description,
                        Status = (Status)request.Status,
                        IsUnitCreated = false,
                        DateCreated = DateTime.Now
                    };

                    _db.Buildings.Add(Building);
                    await _db.SaveChangesAsync();

                    #endregion                    

                    return await Task.FromResult(new BuildingResponse
                    {
                        IsOk = true,
                        Response = $"Your Building {request.BuildingName} added successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new BuildingResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Building Name Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new BuildingResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateBuilding
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<BuildingResponse> UpdateBuilding(BuildingRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Buildings.Where(x => x.BuildingId == Guid.Parse(request.BuildingId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.BuildingName != null)
                        ifExists.BuildingName = request.BuildingName;
                    else ifExists.BuildingName = ifExists.BuildingName;

                    if (request.BuildingPrefix != null)
                        ifExists.BuildingPrefix = request.BuildingPrefix;
                    else ifExists.BuildingPrefix = ifExists.BuildingPrefix;

                    if (request.TotalFloor != 0)
                        ifExists.TotalFloor = request.TotalFloor;
                    else ifExists.TotalFloor = ifExists.TotalFloor;

                    if (request.UnitPerFloor != 0)
                        ifExists.UnitPerFloor = request.UnitPerFloor;
                    else ifExists.UnitPerFloor = ifExists.UnitPerFloor;

                    if (request.Description != null)
                        ifExists.Description = request.Description;
                    else ifExists.Description = ifExists.Description;

                    if ((Status)request.Status != Status.Null)
                        ifExists.Status = (Status)request.Status;
                    else ifExists.Status = ifExists.Status;

                    ifExists.DateModified = DateTime.Now;

                    _db.Buildings.Update(ifExists);
                    await _db.SaveChangesAsync();

                    return await Task.FromResult(new BuildingResponse
                    {
                        IsOk = true,
                        Response = $"Your Building {request.BuildingName} profile updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new BuildingResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Building profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new BuildingResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region GetBuildingById
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<BuildingRequest> GetBuildingById(BuildingLookupModel request, ServerCallContext context)
        {
            try
            {
                BuildingRequest BuildingRequest = new();
                var ifExists = await _db.Buildings.Where(i => i.BuildingId == Guid.Parse(request.BuildingId)).Include(u => u.Units).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    BuildingRequest.BuildingId = ifExists.BuildingId.ToString();
                    BuildingRequest.BuildingName = ifExists.BuildingName;
                    BuildingRequest.BuildingPrefix = ifExists.BuildingPrefix;
                    BuildingRequest.TotalFloor = ifExists.TotalFloor;
                    BuildingRequest.UnitPerFloor = ifExists.UnitPerFloor;
                    BuildingRequest.Description = ifExists.Description;
                    BuildingRequest.Status = (StatusModel)ifExists.Status;
                    return await Task.FromResult(BuildingRequest);
                }
                else
                {
                    BuildingRequest.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(BuildingRequest);
                }
            }
            catch (Exception ex)
            {
                BuildingRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
        #endregion

        #region GetAllBuildings
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<BuildingsList> GetAllBuildings(Empty request, ServerCallContext context)
        {
            BuildingsList obj = new BuildingsList();
            try
            {
                List<BuildingRequest> BuildingList = new List<BuildingRequest>();
                var Buildings = await _db.Buildings.Include(u => u.Units).ToListAsync();

                if (Buildings.Count != 0)
                {
                    foreach (var Building in Buildings)
                    {
                        BuildingRequest buildingRequest = new BuildingRequest()
                        {
                            BuildingId = Building.BuildingId.ToString(),
                            BuildingName = Building.BuildingName,
                            BuildingPrefix = Building.BuildingPrefix,
                            TotalFloor = Building.TotalFloor,
                            UnitPerFloor = Building.UnitPerFloor,
                            Description = Building.Description,
                            Status = (StatusModel)Building.Status
                        };

                        if (Building.Residence != null)
                        {
                            ResidenceRequest residenceRequest = new ResidenceRequest()
                            {
                                ResidenceId = Building.Residence.ResidenceId.ToString(),
                                ResidenceName = Building.Residence.ResidenceName,
                            };
                            buildingRequest.Residence = residenceRequest;
                        }
                        else
                        {
                            buildingRequest.Residence = null;
                        }

                        BuildingList.Add(buildingRequest);
                    }
                    obj.Items.AddRange(BuildingList);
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

        #region DeleteBuilding
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<BuildingResponse> DeleteBuilding(BuildingLookupModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Buildings.Where(x => x.BuildingId == Guid.Parse(request.BuildingId)).FirstOrDefaultAsync();

                if (ifExists == null)
                    return await Task.FromResult(new BuildingResponse()
                    {
                        IsOk = false,
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });

                _db.Buildings.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new BuildingResponse
                {
                    IsOk = true,
                    Response = $"Building deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new BuildingResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion
    }
}
