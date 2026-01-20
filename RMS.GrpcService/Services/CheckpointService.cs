using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class CheckpointService : RpcCheckpoint.RpcCheckpointBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public CheckpointService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
		#endregion

		#region InsertCheckpoint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard")]
		public override async Task<CheckpointResponse> CheckpointVisit(CheckpointVisitRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Checkpoints.Where(x => x.CheckpointId == Guid.Parse(request.CheckpointId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					#region Checkpoint Stuff

					var residence = new Residence();

					if (request.ResidenceId != null)
					{
						residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
					}

                    GuardCheckpoint Checkpoint = new GuardCheckpoint()
                    {
                        GuardCheckpointId = Guid.NewGuid(),
                        CheckpointId = Guid.Parse(request.CheckpointId),
                        ResidenceId = Guid.Parse(request!.ResidenceId!),
                        UserId = Guid.Parse(request.UserId),
                        CheckDate = DateTime.Now,
                        Status = true,
                        Proof = request.Proof.ToByteArray(),
                        Location = request.Location,


                    };

                    if (request.Proof2.Length != 0)
                    {
                        Checkpoint.Proof2 = request.Proof2.ToByteArray();
                    }
                    if (request.Proof3.Length != 0)
                    {
                        Checkpoint.Proof3 = request.Proof3.ToByteArray();
                    }
                    if (request.Proof4.Length != 0)
                    {
                        Checkpoint.Proof4 = request.Proof4.ToByteArray();
                    }

                    _db.GuardCheckpoints.Add(Checkpoint);
					await _db.SaveChangesAsync();

					#endregion

					return await Task.FromResult(new CheckpointResponse
					{
						IsOk = true,
						Response = $"Your Checkpoint Visit successfully."
					});
				}
				else
				{
					return await Task.FromResult(new CheckpointResponse
					{
						IsOk = false,
						Error = new() { Message = $"Invalide Checkpoint.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new CheckpointResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region InsertCheckpoint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard")]
        public override async Task<CheckpointResponse> InsertCheckpoint(CheckpointRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Checkpoints.Where(x => x.Title == request.Title).FirstOrDefaultAsync();

                if (ifExists == null)
                {

                    if (request.CheckpointCont != "0")
                    {
                        for (int i = 1; i <= int.Parse(request.CheckpointCont); i++)
                        {
							#region Checkpoint Stuff

							var residence = new Residence();

							if (request.ResidenceId != null)
							{
								residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
							}

							Checkpoint Checkpoint = new Checkpoint()
							{
								CheckpointId = Guid.NewGuid(),
								Title = request.Title +" "+ i,
								Description = request.Description,
								Status = (Status)request.Status,
								File = request.File.ToByteArray(),
								Residence = residence,
								DateCreated = DateTime.Now
							};

							_db.Checkpoints.Add(Checkpoint);
							await _db.SaveChangesAsync();

							#endregion

						}

					}
                    else 
                    {
						return await Task.FromResult(new CheckpointResponse
						{
							IsOk = false,
							Error = new() { Message = $"Please Enter Number Of Checkpoint.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
						});
					}
					                  

                    return await Task.FromResult(new CheckpointResponse
                    {
                        IsOk = true,
                        Response = $"Your Checkpoint added successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new CheckpointResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Checkpoint Title Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new CheckpointResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateCheckpoint
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<CheckpointResponse> UpdateCheckpoint(CheckpointRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Checkpoints.Where(x => x.CheckpointId == Guid.Parse(request.CheckpointId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.Title != null)
                        ifExists.Title = request.Title;
                    else ifExists.Title = ifExists.Title;

                    if (request.Description != null)
                        ifExists.Description = request.Description;
                    else ifExists.Description = ifExists.Description;

                    if ((Status)request.Status != Status.Null)
                        ifExists.Status = (Status)request.Status;
                    else ifExists.Status = ifExists.Status;

                    if (request.File.Count() != 0)
                        ifExists.File = request.File.ToByteArray();
                    else ifExists.File = ifExists.File;

                    ifExists.DateModified = DateTime.Now;

                    _db.Checkpoints.Update(ifExists);
                    await _db.SaveChangesAsync();

                    return await Task.FromResult(new CheckpointResponse
                    {
                        IsOk = true,
                        Response = $"Checkpoint details updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new CheckpointResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Checkpoint Info.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new CheckpointResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
		#endregion

		#region GetCheckpointVisiteById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard")]
		public override async Task<CheckpointVisitRequest> GetVisiteCheckpointById(CheckpointRequest request, ServerCallContext context)
		{
			try
			{
				CheckpointVisitRequest Checkpoint = new();
				var ifExists = await _db.GuardCheckpoints.Where(i => i.GuardCheckpointId == Guid.Parse(request.CheckpointId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					Checkpoint.CheckpointId = ifExists.CheckpointId.ToString();
					Checkpoint.Proof = ByteString.CopyFrom(ifExists.Proof);
					Checkpoint.CheckDate = ifExists.CheckDate.ToString();					
					return await Task.FromResult(Checkpoint);
				}
				else
				{
					Checkpoint.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(Checkpoint);
				}
			}
			catch (Exception ex)
			{
				CheckpointVisitRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetCheckpointById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard")]
        public override async Task<CheckpointRequest> GetCheckpointById(CheckpointLookupModel request, ServerCallContext context)
        {
            try
            {
                CheckpointRequest Checkpoint = new();
                var ifExists = await _db.Checkpoints.Where(i => i.CheckpointId == Guid.Parse(request.CheckpointId)).Include(u => u.Residence).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    Checkpoint.CheckpointId = ifExists.CheckpointId.ToString();
                    Checkpoint.Title = ifExists.Title;
                    Checkpoint.Description = ifExists.Description;
                    Checkpoint.Status = (StatusModel)ifExists.Status;
					if (ifExists.Residence != null)
					{
						ResidenceRequest residenceRequest = new ResidenceRequest()
						{
							ResidenceId = ifExists.Residence.ResidenceId.ToString(),
							ResidenceName = ifExists.Residence.ResidenceName,
						};
						Checkpoint.Residence = residenceRequest;
					}
					else
					{
						Checkpoint.Residence = null;
					}
					return await Task.FromResult(Checkpoint);
                }
                else
                {
                    Checkpoint.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(Checkpoint);
                }
            }
            catch (Exception ex)
            {
                CheckpointRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
        #endregion

        #region GetAllCheckpoints
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<CheckpointsList> GetAllCheckpoints(ResCheckpointLookupModel request, ServerCallContext context)
        {
            CheckpointsList obj = new CheckpointsList();
            try
            {
                List<CheckpointRequest> CheckpointsList = new List<CheckpointRequest>();

                var residence = new Residence();

                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }

                var Checkpoints = await _db.Checkpoints.Where(x => x.Residence == residence).Include(r => r.Residence).ToListAsync();

                if (Checkpoints.Count != 0)
                {
                    foreach (var ser in Checkpoints)
                    {
                        CheckpointRequest CheckpointRequest = new CheckpointRequest()
                        {
                            CheckpointId = ser.CheckpointId.ToString(),
                            Title = ser.Title,
                            File = ByteString.CopyFrom(ser.File),
                            Description = ser.Description,
                            Status = (StatusModel)ser.Status
                        };

                        if (ser.Residence != null)
                        {
                            ResidenceRequest residenceRequest = new ResidenceRequest()
                            {
                                ResidenceId = ser.Residence.ResidenceId.ToString(),
                                ResidenceName = ser.Residence.ResidenceName,
                            };
                            CheckpointRequest.Residence = residenceRequest;
                        }
                        else
                        {
                            CheckpointRequest.Residence = null;
                        }

                        CheckpointsList.Add(CheckpointRequest);
                    }
                    obj.Items.AddRange(CheckpointsList);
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

		#region GetAllCheckpoints
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<VisiteCheckpointsList> GetAllVisiteFilterCheckpoints(CheckpointVisitRequest request, ServerCallContext context)
		{
			VisiteCheckpointsList obj = new VisiteCheckpointsList();
			try
			{
				List<CheckpointVisitRequest> CheckpointsList = new List<CheckpointVisitRequest>();
			 
				DateTime FromDate = DateTime.Parse(request.DateCreated);
				DateTime ToDate = DateTime.Parse(request.DateModified);

				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

                var Checkpoints =  await _db.GuardCheckpoints.Where(x => x.ResidenceId == residence!.ResidenceId && x.CheckDate.Date >= FromDate.Date && x.CheckDate.Date <= ToDate.Date).OrderByDescending(i => i.CheckDate).ToListAsync();

				if (request.UserId != Guid.Empty.ToString())
                {
					Checkpoints = await _db.GuardCheckpoints.Where(x => x.ResidenceId == residence!.ResidenceId && x.CheckDate.Date >= FromDate.Date && x.CheckDate.Date <= ToDate.Date && x.UserId == Guid.Parse(request.UserId)).OrderByDescending(i => i.CheckDate).ToListAsync();
				}
				if (request.CheckpointId != Guid.Empty.ToString())
				{
					Checkpoints = await _db.GuardCheckpoints.Where(x => x.ResidenceId == residence!.ResidenceId && x.CheckDate.Date >= FromDate.Date && x.CheckDate.Date <= ToDate.Date && x.CheckpointId == Guid.Parse(request.CheckpointId)).OrderByDescending(i => i.CheckDate).ToListAsync();
				}

				if (request.CheckpointId != Guid.Empty.ToString() && request.UserId != Guid.Empty.ToString())
				{
					Checkpoints = await _db.GuardCheckpoints.Where(x => x.ResidenceId == residence!.ResidenceId && x.CheckDate.Date >= FromDate.Date && x.CheckDate.Date <= ToDate.Date && x.UserId == Guid.Parse(request.UserId) && x.CheckpointId == Guid.Parse(request.CheckpointId)).OrderByDescending(i => i.CheckDate).ToListAsync();
				}

				if (residence != null)
				{
					foreach (var ser in Checkpoints)
					{
						var VCheckpoint = await _db.Checkpoints.Where(x => x.CheckpointId == ser.CheckpointId).SingleOrDefaultAsync();
						if (VCheckpoint != null)
						{
							var VUser = await _db.Users.Where(x => x.UserId == ser.UserId).SingleOrDefaultAsync();

							CheckpointVisitRequest CheckpointRequest = new CheckpointVisitRequest()
							{
								CheckpointId = VCheckpoint!.Title,
								UserId = VUser!.FirstName + " " + VUser!.LastName,
								CheckDate = ser.CheckDate.ToString(),
								Proof = ByteString.CopyFrom(ser.Proof),
								Status = ser.Status,
								VisiteCheckpointId = ser.GuardCheckpointId.ToString(),
								Location = ser.Location,

							};
                            if (ser.Proof2 != null)
                            {
                                CheckpointRequest.Proof2 = ByteString.CopyFrom(ser.Proof2);
                            }
                            if (ser.Proof3 != null)
                            {
                                CheckpointRequest.Proof3 = ByteString.CopyFrom(ser.Proof3);
                            }
                            if (ser.Proof4 != null)
                            {
                                CheckpointRequest.Proof4 = ByteString.CopyFrom(ser.Proof4);
                            }
                            CheckpointsList.Add(CheckpointRequest);

						}

					}
					obj.Items.AddRange(CheckpointsList);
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

		#region GetAllCheckpoints
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<VisiteCheckpointsList> GetAllVisiteCheckpoints(ResCheckpointLookupModel request, ServerCallContext context)
		{
			VisiteCheckpointsList obj = new VisiteCheckpointsList();
			try
			{
				List<CheckpointVisitRequest> CheckpointsList = new List<CheckpointVisitRequest>();

				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				     var Checkpoints = await _db.GuardCheckpoints.Where(x => x.ResidenceId == residence!.ResidenceId).OrderByDescending(i => i.CheckDate).ToListAsync();

				if (residence != null)
				{
					foreach (var ser in Checkpoints)
					{
						var VCheckpoint = await _db.Checkpoints.Where(x => x.CheckpointId == ser.CheckpointId).SingleOrDefaultAsync();
                        if (VCheckpoint != null)
                        {
                            var VUser = await _db.Users.Where(x => x.UserId == ser.UserId).SingleOrDefaultAsync();

                            CheckpointVisitRequest CheckpointRequest = new CheckpointVisitRequest()
                            {
                                CheckpointId = VCheckpoint!.Title,
                                UserId = VUser!.FirstName+" "+ VUser!.LastName,
                                CheckDate = ser.CheckDate.ToString(),
                                Proof = ByteString.CopyFrom(ser.Proof),
                                Status = ser.Status,
                                VisiteCheckpointId = ser.GuardCheckpointId.ToString(),

                            };

                            CheckpointsList.Add(CheckpointRequest);

                        }
                       
					}
					obj.Items.AddRange(CheckpointsList);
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

		#region DeleteCheckpoint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<CheckpointResponse> DeleteCheckpoint(CheckpointLookupModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Checkpoints.Where(x => x.CheckpointId == Guid.Parse(request.CheckpointId)).FirstOrDefaultAsync();

                if (ifExists == null)
                    return await Task.FromResult(new CheckpointResponse()
                    {
                        IsOk = false,
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });

                _db.Checkpoints.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new CheckpointResponse
                {
                    IsOk = true,
                    Response = $"Checkpoint deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new CheckpointResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

    }
}
