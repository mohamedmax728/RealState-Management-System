using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using NLog.Fluent;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using System.Data;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Text;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class TechnicianService : RpcTechnician.RpcTechnicianBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public TechnicianService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region App Stuff

		#region UpdateTechnician
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,Technician")]
		public override async Task<TechnicianResponse> StatusUpdateTechnician(TechnicianRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Technicians.Where(x => x.TechnicianId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					var technician = new User();
					var management = new Management();

					if (request.TechnicianUserId != null)
					{
						technician = await _db.Users.Where(x => x.UserId == Guid.Parse(request.TechnicianUserId)).FirstOrDefaultAsync();
					}



					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					if (request.Remark != null)
						ifExists.Remark = request.Remark;
					else ifExists.Remark = ifExists.Remark;

					ifExists.DateModified = DateTime.Now;

					if (request.Proof != null)
					{
						ifExists.Proof = request.Proof.ToByteArray();
					}
					_db.Technicians.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new TechnicianResponse
					{
						IsOk = true,
						Response = $"Technician {technician?.FirstName + technician?.LastName} job updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new TechnicianResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Technician profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetAllPendingTechnicians
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,Technician")]
		public override async Task<TechniciansList> GetPendingTechnicianById(TechnicianLookupModel request, ServerCallContext context)
		{
			TechniciansList obj = new TechniciansList();
			try
			{
				List<TechnicianRequest> TechnicianList = new List<TechnicianRequest>();
				var Technicians = await _db.Technicians.Where(i => i.TechnicianUser.UserId == Guid.Parse(request.TechnicianId) && i.Status == Status.Pending).ToListAsync();

				if (Technicians.Count != 0)
				{
					foreach (var Technician in Technicians)
					{
						TechnicianRequest TechnicianRequest = new TechnicianRequest()
						{

							TechnicianId = Technician.TechnicianId.ToString(),
							TechnicianUserId = Technician.TechnicianUser?.UserId.ToString(),
							TechnicianName = Technician.TechnicianUser?.FirstName + Technician.TechnicianUser?.LastName,
							ManagementId = Technician.Management?.Name,
							JobTitle = Technician.JobTitle,
							Description = Technician.Description,
							Priorities = (PrioritiesModel)Technician.Priorities,
							Status = (StatusModel)Technician.Status,
							DateCreated = DateTime.Parse(Technician.DateCreated.ToString()).ToString("dd/MM/yyyy"),
						};

						TechnicianList.Add(TechnicianRequest);

						var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == Technician).ToListAsync();
						if (techdoc != null)
						{
							List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
							foreach (var item in techdoc)
							{
								TechnicianDocsModel technicianDocsModel = new()
								{
									TechnicianDocId = item.TechnicianDocId.ToString(),
									FileName = item.FileName,
									File = ByteString.CopyFrom(item?.File),
									FileType = item!.FileType,
								};
								technicianDocsModels.Add(technicianDocsModel);
							}


							TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


						}
					}
					obj.Items.AddRange(TechnicianList);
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

		#region GetAllActiveTechnicians
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,Technician")]
		public override async Task<TechniciansList> GetActiveTechnicianById(TechnicianLookupModel request, ServerCallContext context)
		{
			TechniciansList obj = new TechniciansList();
			try
			{
				List<TechnicianRequest> TechnicianList = new List<TechnicianRequest>();
				var Technicians = await _db.Technicians.Where(i => i.TechnicianUser.UserId == Guid.Parse(request.TechnicianId) && i.Status == Status.Active).ToListAsync();

				if (Technicians.Count != 0)
				{
					foreach (var Technician in Technicians)
					{
						TechnicianRequest TechnicianRequest = new TechnicianRequest()
						{
							TechnicianId = Technician.TechnicianId.ToString(),
							TechnicianUserId = Technician.TechnicianUser?.UserId.ToString(),
							TechnicianName = Technician.TechnicianUser?.FirstName + Technician.TechnicianUser?.LastName,
							ManagementId = Technician.Management?.Name,
							JobTitle = Technician.JobTitle,
							Description = Technician.Description,
							Status = (StatusModel)Technician.Status,
							Priorities = (PrioritiesModel)Technician.Priorities,
							DateCreated = DateTime.Parse(Technician.DateCreated.ToString()).ToString("dd/MM/yyyy"),
						};

						TechnicianList.Add(TechnicianRequest);

						var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == Technician).ToListAsync();
						if (techdoc != null)
						{
							List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
							foreach (var item in techdoc)
							{
								TechnicianDocsModel technicianDocsModel = new()
								{
									TechnicianDocId = item.TechnicianDocId.ToString(),
									FileName = item.FileName,
									File = ByteString.CopyFrom(item?.File),
									FileType = item!.FileType,
								};
								technicianDocsModels.Add(technicianDocsModel);
							}


							TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


						}
					}
					obj.Items.AddRange(TechnicianList);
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

		#region GetAllCompleteTechnicians
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,Technician")]
		public override async Task<TechniciansList> GetCompleteTechnicianById(TechnicianLookupModel request, ServerCallContext context)
		{
			TechniciansList obj = new TechniciansList();
			try
			{
				List<TechnicianRequest> TechnicianList = new List<TechnicianRequest>();
				var Technicians = await _db.Technicians.Where(i => i.TechnicianUser.UserId == Guid.Parse(request.TechnicianId) && i.Status == Status.Finished).ToListAsync();

				if (Technicians.Count != 0)
				{
					foreach (var Technician in Technicians)
					{
						TechnicianRequest TechnicianRequest = new TechnicianRequest()
						{
							TechnicianId = Technician.TechnicianId.ToString(),
							TechnicianUserId = Technician.TechnicianUser?.UserId.ToString(),
							TechnicianName = Technician.TechnicianUser?.FirstName + Technician.TechnicianUser?.LastName,
							ManagementId = Technician.Management?.Name,
							JobTitle = Technician.JobTitle,
							Description = Technician.Description,
							Remark = Technician.Remark,
							Status = (StatusModel)Technician.Status,
							Priorities = (PrioritiesModel)Technician.Priorities,
							DateCreated = DateTime.Parse(Technician.DateCreated.ToString()).ToString("dd/MM/yyyy"),
							DateModified = DateTime.Parse(Technician.DateModified.ToString()).ToString("dd/MM/yyyy"),
						};
						if (Technician.Proof != null)
						{
							TechnicianRequest.Proof = ByteString.CopyFrom(Technician.Proof);
						}

						TechnicianList.Add(TechnicianRequest);

						var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == Technician).ToListAsync();
						if (techdoc != null)
						{
							List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
							foreach (var item in techdoc)
							{
								TechnicianDocsModel technicianDocsModel = new()
								{
									TechnicianDocId = item.TechnicianDocId.ToString(),
									FileName = item.FileName,
									File = ByteString.CopyFrom(item?.File),
									FileType = item!.FileType,
								};
								technicianDocsModels.Add(technicianDocsModel);
							}


							TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


						}
					}
					obj.Items.AddRange(TechnicianList);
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

		#endregion

		#region InsertTechnician
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechnicianResponse> InsertTechnician(TechnicianRequest request, ServerCallContext context)
		{
			try
			{
				#region Technician Stuff
				var technician = new User();
				var management = new Management();
				SendNotification notification = new SendNotification();
				if (request.TechnicianUserId != null)
				{
					technician = await _db.Users.Where(x => x.UserId == Guid.Parse(request.TechnicianUserId)).FirstOrDefaultAsync();
				}
				// You're  receive logged in userId
				if (request.ManagementId != null)
				{
					var user = await _db.Users.Where(x => x.UserId == Guid.Parse(request.TechnicianUserId!)).Include(r => r.Residence).FirstOrDefaultAsync();
					if (user != null)
						management = await _db.Managements.Where(x => x.Residence == user.Residence).FirstOrDefaultAsync();
				}

				Technician Technician = new Technician()
				{
					TechnicianId = Guid.NewGuid(),
					TechnicianUser = technician,
					Management = management,
					JobTitle = request.JobTitle,
					Description = request.Description,
					Status = (Status)request.Status,
					Priorities = (Priorities)request.Priorities,
					DateCreated = DateTime.Now
				};

				_db.Technicians.Add(Technician);
				await _db.SaveChangesAsync();

				if (request.TechnicianDocs.Count != 0)
				{
					foreach (var item in request.TechnicianDocs)
					{
						TechnicianDocs TechnicianDocs = new()
						{
							TechnicianDocId = Guid.NewGuid(),
							File = item.File.ToArray(),
							FileName = item.FileName,
							FileType = item.FileType,
							Technician = Technician
						};

						_db.TechnicianDocs.Add(TechnicianDocs);
						await _db.SaveChangesAsync();
					}
				}

				_ = notification.HitNotification(technician!.DeviceToken!, request.JobTitle, request.Priorities.ToString());



				#endregion

				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = true,
					Response = $"Job created to {technician?.FirstName + technician?.LastName} technician successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateTechnician
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<TechnicianResponse> UpdateTechnician(TechnicianRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Technicians.Where(x => x.TechnicianId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					var technician = new User();
					var management = new Management();

					if (request.TechnicianUserId != null)
					{
						technician = await _db.Users.Where(x => x.UserId == Guid.Parse(request.TechnicianUserId)).FirstOrDefaultAsync();
					}
					// You're  receive logged in userId
					if (request.ManagementId != null)
					{
						var user = await _db.Users.Where(x => x.UserId == Guid.Parse(request.ManagementId)).Include(r => r.Residence).FirstOrDefaultAsync();
						if (user != null)
							management = await _db.Managements.Where(x => x.Residence == user.Residence).FirstOrDefaultAsync();
					}

					if (request.TechnicianUserId != null)
						ifExists.TechnicianUser = technician;
					else ifExists.TechnicianUser = ifExists.TechnicianUser;

					if (request.ManagementId != null)
						ifExists.Management = management;
					else ifExists.Management = ifExists.Management;

					if (request.JobTitle != null)
						ifExists.JobTitle = request.JobTitle;
					else ifExists.JobTitle = ifExists.JobTitle;

					if (request.Description != null)
						ifExists.Description = request.Description;
					else ifExists.Description = ifExists.Description;

					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					if ((Priorities)request.Priorities != Priorities.PrioritiesNull)
						ifExists.Priorities = (Priorities)request.Priorities;
					else ifExists.Priorities = ifExists.Priorities;

					if (request.Remark != "")
						ifExists.Remark = request.Remark;
					else ifExists.Remark = ifExists.Remark;



					ifExists.DateModified = DateTime.Now;

					_db.Technicians.Update(ifExists);
					await _db.SaveChangesAsync();


					if (request.TechnicianDocs.Count != 0)
					{
						foreach (var item in request.TechnicianDocs)
						{
							TechnicianDocs TechnicianDocs = new()
							{
								TechnicianDocId = Guid.NewGuid(),
								File = item.File.ToArray(),
								FileName = item.FileName,
								FileType = item.FileType,
								Technician = ifExists,
							};

							_db.TechnicianDocs.Add(TechnicianDocs);
							await _db.SaveChangesAsync();
						}
					}

					return await Task.FromResult(new TechnicianResponse
					{
						IsOk = true,
						Response = $"Technician {technician?.FirstName + technician?.LastName} job updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new TechnicianResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Technician profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region ViewTechnicianById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechnicianDocsModel> ViewTechnicianById(TechnicianLookupModel request, ServerCallContext context)
		{
			try
			{
				TechnicianDocsModel TechnicianDocsModel = new();
				var ifExists = await _db.TechnicianDocs.Where(i => i.TechnicianDocId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					TechnicianDocsModel.TechnicianDocId = ifExists.TechnicianDocId.ToString();
					TechnicianDocsModel.FileType = ifExists.FileType;
					TechnicianDocsModel.FileName = ifExists.FileName;
					TechnicianDocsModel.File = ByteString.CopyFrom(ifExists.File);


					return await Task.FromResult(TechnicianDocsModel);
				}
				else
				{
					TechnicianDocsModel.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(TechnicianDocsModel);
				}
			}
			catch (Exception ex)
			{
				TechnicianDocsModel model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetTechnicianById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechnicianRequest> GetTechnicianById(TechnicianLookupModel request, ServerCallContext context)
		{
			try
			{
				TechnicianRequest TechnicianRequest = new();
				var ifExists = await _db.Technicians.Where(i => i.TechnicianId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					TechnicianRequest.TechnicianId = ifExists.TechnicianId.ToString();
					TechnicianRequest.TechnicianUserId = ifExists.TechnicianUser?.UserId.ToString();
					TechnicianRequest.TechnicianName = ifExists.TechnicianUser?.FirstName + ifExists.TechnicianUser?.LastName;
					TechnicianRequest.ManagementId = ifExists.Management?.ManagementId.ToString();
					TechnicianRequest.JobTitle = ifExists.JobTitle;
					TechnicianRequest.Description = ifExists.Description;
                    if (ifExists.Proof != null)
                    {
                        
                    TechnicianRequest.Proof = ByteString.CopyFrom(ifExists.Proof);
                    }
					TechnicianRequest.Status = (StatusModel)ifExists.Status;
					TechnicianRequest.Priorities = (PrioritiesModel)ifExists.Priorities;

					var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == ifExists).ToListAsync();
					if (techdoc != null)
					{
						List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
						foreach (var item in techdoc)
						{
							TechnicianDocsModel technicianDocsModel = new()
							{
								TechnicianDocId = item.TechnicianDocId.ToString(),
								FileName = item.FileName,
								File = ByteString.CopyFrom(item?.File),
								FileType = item!.FileType,
							};
							technicianDocsModels.Add(technicianDocsModel);
						}


						TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


					}
					return await Task.FromResult(TechnicianRequest);
				}
				else
				{
					TechnicianRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(TechnicianRequest);
				}
			}
			catch (Exception ex)
			{
				TechnicianRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetAllTechnicians
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechniciansList> GetAllTechnicians(Empty request, ServerCallContext context)
		{
			TechniciansList obj = new TechniciansList();
			try
			{
				List<TechnicianRequest> TechnicianList = new List<TechnicianRequest>();
				var Technicians = await _db.Technicians.ToListAsync();

				if (Technicians.Count != 0)
				{
					foreach (var Technician in Technicians)
					{
						TechnicianRequest TechnicianRequest = new TechnicianRequest()
						{
							TechnicianId = Technician.TechnicianId.ToString(),
							TechnicianUserId = Technician.TechnicianUser?.UserId.ToString(),
							TechnicianName = Technician.TechnicianUser?.FirstName + Technician.TechnicianUser?.LastName,
							ManagementId = Technician.Management?.ManagementId.ToString(),
							JobTitle = Technician.JobTitle,
							Description = Technician.Description,
							Remark = Technician.Remark,
							DateCreated = Technician.DateCreated.ToString(),
							DateModified = Technician!.DateModified!.ToString(),
							Status = (StatusModel)Technician.Status,
							Priorities = (PrioritiesModel)Technician.Priorities,
					    };
						if (Technician.Proof != null)
                        {
							TechnicianRequest.Proof = ByteString.CopyFrom(Technician.Proof);
                        }

                        TechnicianList.Add(TechnicianRequest);

						var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == Technician).ToListAsync();
						if (techdoc != null)
						{
							List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
							foreach (var item in techdoc)
							{
								TechnicianDocsModel technicianDocsModel = new()
								{
									TechnicianDocId = item.TechnicianDocId.ToString(),
									FileName = item.FileName,
									File = ByteString.CopyFrom(item?.File),
									FileType = item!.FileType,
								};
								technicianDocsModels.Add(technicianDocsModel);
							}


							TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


						}
					}
					obj.Items.AddRange(TechnicianList);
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

		#region GetAllTechniciansFilter
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechniciansList> GetAllTechniciansFilter(TechnicianRequest request, ServerCallContext context)
		{
			TechniciansList obj = new TechniciansList();
			DateTime FromDate = DateTime.Parse(request.DateCreated);
			DateTime ToDate = DateTime.Parse(request.DateModified);
			try
			{
				List<TechnicianRequest> TechnicianList = new List<TechnicianRequest>();
				var Technicians = await _db.Technicians.Where( i =>  i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				//Filter User,status,priorities
                if (request.TechnicianUserId != Guid.Empty.ToString() && request.Priorities != PrioritiesModel.PrioritiesNull && request.Status != StatusModel.Snull)
                {
					Technicians = await _db.Technicians.Where(i => i.Priorities == (Priorities)request.Priorities && i.Status == (Status)request.Status && i.TechnicianUser!.UserId == Guid.Parse(request.TechnicianUserId) && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				//Filter status,priorities
				if (request.Priorities != PrioritiesModel.PrioritiesNull && request.Status != StatusModel.Snull)
				{
					Technicians = await _db.Technicians.Where(i => i.Priorities == (Priorities)request.Priorities && i.Status == (Status)request.Status   && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				//Filter priorities
				if (request.Priorities != PrioritiesModel.PrioritiesNull)
				{
					Technicians = await _db.Technicians.Where(i => i.Priorities == (Priorities)request.Priorities  && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				//Filter status
				if ( request.Status != StatusModel.Snull)
				{
					Technicians = await _db.Technicians.Where(i => i.Status == (Status)request.Status && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				//Filter User,status
				if (request.TechnicianUserId != Guid.Empty.ToString() && request.Priorities != PrioritiesModel.PrioritiesNull && request.Status != StatusModel.Snull)
				{
					Technicians = await _db.Technicians.Where(i =>   i.Status == (Status)request.Status && i.TechnicianUser!.UserId == Guid.Parse(request.TechnicianUserId) && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				//Filter User,priorities
				if (request.TechnicianUserId != Guid.Empty.ToString() && request.Priorities != PrioritiesModel.PrioritiesNull && request.Status != StatusModel.Snull)
				{
					Technicians = await _db.Technicians.Where(i => i.Priorities == (Priorities)request.Priorities &&  i.TechnicianUser!.UserId == Guid.Parse(request.TechnicianUserId) && i.DateCreated.Date >= FromDate.Date && i.DateCreated.Date <= ToDate.Date).ToListAsync();
				}
				if (Technicians.Count != 0)
				{
					foreach (var Technician in Technicians)
					{
						TechnicianRequest TechnicianRequest = new TechnicianRequest()
						{
							TechnicianId = Technician.TechnicianId.ToString(),
							TechnicianUserId = Technician.TechnicianUser?.UserId.ToString(),
							TechnicianName = Technician.TechnicianUser?.FirstName + Technician.TechnicianUser?.LastName,
							ManagementId = Technician.Management?.ManagementId.ToString(),
							JobTitle = Technician.JobTitle,
							Remark = Technician.Remark != null ? Technician.Remark :"",
							Description = Technician.Description,
							DateCreated = Technician.DateCreated.ToString(),
							DateModified = Technician!.DateModified!.ToString() != null ? Technician.DateModified!.ToString() : "",
                            Status = (StatusModel)Technician.Status,
							Priorities = (PrioritiesModel)Technician.Priorities,
						};
						if (Technician.Proof != null)
						{
							TechnicianRequest.Proof = ByteString.CopyFrom(Technician.Proof);
						}

						TechnicianList.Add(TechnicianRequest);

						var techdoc = await _db.TechnicianDocs.Where(i => i.Technician == Technician).ToListAsync();
						if (techdoc != null)
						{
							List<TechnicianDocsModel> technicianDocsModels = new List<TechnicianDocsModel>();
							foreach (var item in techdoc)
							{
								TechnicianDocsModel technicianDocsModel = new()
								{
									TechnicianDocId = item.TechnicianDocId.ToString(),
									FileName = item.FileName,
									File = ByteString.CopyFrom(item?.File),
									FileType = item!.FileType,
								};
								technicianDocsModels.Add(technicianDocsModel);
							}


							TechnicianRequest.TechnicianDocs.Add(technicianDocsModels);


						}
					}
					obj.Items.AddRange(TechnicianList);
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


		#region DeleteTechnician
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechnicianResponse> DeleteTechnician(TechnicianLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExistsDoc = await _db.TechnicianDocs.Where(x => x.Technician!.TechnicianId == Guid.Parse(request.TechnicianId)).ToListAsync();

				if (ifExistsDoc != null)
				{

					_db.TechnicianDocs.RemoveRange(ifExistsDoc);
					await _db.SaveChangesAsync();
				}
					 


				var ifExists = await _db.Technicians.Where(x => x.TechnicianId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new TechnicianResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});


				_db.Technicians.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = true,
					Response = $"Technician deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region DeleteTechnicianDocument
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<TechnicianResponse> DeleteTechnicianDocument(TechnicianLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.TechnicianDocs.Where(x => x.TechnicianDocId == Guid.Parse(request.TechnicianId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new TechnicianResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				_db.TechnicianDocs.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = true,
					Response = $"Technician Document deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new TechnicianResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
