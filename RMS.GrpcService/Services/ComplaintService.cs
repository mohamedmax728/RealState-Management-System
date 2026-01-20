using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class ComplaintService : RpcComplaint.RpcComplaintBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public ComplaintService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertComplaint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ComplaintResponse> InsertComplaint(ComplaintRequest request, ServerCallContext context)
		{
			try
			{
				#region Complaint Stuff
				var user = new User();
				var residence = new Residence();

				if (request.UserId != null && request.UserId != "" && request.ResidenceId != null && request.ResidenceId != "")
				{
					user = await _db.Users.FindAsync(Guid.Parse(request.UserId));
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				Complaint complaint = new Complaint()
				{
					ComplaintId = Guid.NewGuid(),
					User = user,
					Residence = residence,
					Subject = request.Subject,
					Message = request.Message,
					Status = (Status)request.Status,
					DateCreated = DateTime.Now
				};
				_db.Complaints.Add(complaint);
				await _db.SaveChangesAsync();


				if (request.ComplaintDocs.Count != 0)
				{
					foreach (var item in request.ComplaintDocs)
					{
						ComplaintDocs ComplaintDocs = new()
						{
							ComplaintDocId = Guid.NewGuid(),
							File = item.File.ToArray(),
							FileName = item.FileName,
							FileType = item.FileType,
							Complaint = complaint
						};

						_db.ComplaintDocs.Add(ComplaintDocs);
						await _db.SaveChangesAsync();
					}
				}

				#endregion

				return await Task.FromResult(new ComplaintResponse
				{
					IsOk = true,
					Response = $"Hello, {user?.FirstName + " " + user?.LastName} your complaint created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ComplaintResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateComplaint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ComplaintResponse> UpdateComplaint(ComplaintRequest request, ServerCallContext context)
		{
			try
			{
				SendNotification notification = new SendNotification();
				var ifExists = await _db.Complaints.Where(x => x.ComplaintId == Guid.Parse(request.ComplaintId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					ifExists.DateModified = DateTime.Now;

					_db.Complaints.Update(ifExists);
					await _db.SaveChangesAsync();

					//Send Notification

					var user = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

					_ = notification.HitNotification(user!.DeviceToken!, "Complaint Status", "Your Complaint Status is "+ (Status)request.Status);

					return await Task.FromResult(new ComplaintResponse
					{
						IsOk = true,
						Response = $"Complaint status updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new ComplaintResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Complaint profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ComplaintResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetComplaintById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<ComplaintRequest> GetComplaintById(ComplaintLookupModel request, ServerCallContext context)
		{
			try
			{
				ComplaintRequest complaintRequest = new();
				var ifExists = await _db.Complaints.Where(i => i.ComplaintId == Guid.Parse(request.ComplaintId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					complaintRequest.ComplaintId = ifExists.ComplaintId.ToString();
					complaintRequest.Subject = ifExists.Subject;
					complaintRequest.Message = ifExists.Message;
					complaintRequest.Status = (StatusModel)ifExists.Status;

					if (ifExists.ComplaintDocs != null)
					{
						List<ComplaintDocsModel> complaintDocs = new List<ComplaintDocsModel>();

						foreach (var item in ifExists.ComplaintDocs)
						{
							ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
							{
								ComplaintDocId = item.ComplaintDocId.ToString(),
								File = ByteString.CopyFrom(item?.File),
								FileName = item?.FileName,
								FileType = item?.FileType
							};
							complaintDocs.Add(complaintDoc);
						}
						complaintRequest.ComplaintDocs.Add(complaintDocs);
					}

					return await Task.FromResult(complaintRequest);
				}
				else
				{
					complaintRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(complaintRequest);
				}
			}
			catch (Exception ex)
			{
				ComplaintRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetComplaintDocById
		public override async Task<ComplaintDocsModel> GetComplaintDocById(ComplaintDocLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.ComplaintDocs.Where(i => i.ComplaintDocId == Guid.Parse(request.ComplaintDocId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
					{
						ComplaintDocId = ifExists.ComplaintDocId.ToString(),
						File = ByteString.CopyFrom(ifExists?.File),
						FileName = ifExists?.FileName,
						FileType = ifExists?.FileType
					};

					return await Task.FromResult(complaintDoc);
				}
				else
				{
					return await Task.FromResult(new ComplaintDocsModel()
					{
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ComplaintDocsModel
				{
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}

		}
		#endregion


		#region GetAllComplaints
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ComplaintsList> GetAllComplaints(ResComplaintLookupModel request, ServerCallContext context)
		{
			ComplaintsList obj = new ComplaintsList();
			try
			{
				List<ComplaintRequest> complaintList = new List<ComplaintRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var complaints = await _db.Complaints.Where(x => x.Residence == residence).Include(u => u.User).ToListAsync();



				if (complaints.Count != 0)
				{
					foreach (var complaint in complaints)
					{
						ComplaintRequest complaintRequest = new ComplaintRequest()
						{
							ComplaintId = complaint.ComplaintId.ToString(),
							Subject = complaint.Subject,
							Message = complaint.Message,
							DateCreated = complaint.DateCreated.ToString(),
							DateModified = complaint.DateModified.ToString(),
							Status = (StatusModel)complaint.Status,
						};


						if (complaint.User != null)
						{
							complaintRequest.User = new UserRequest()
							{
								FirstName = complaint?.User?.FirstName,
								LastName = complaint?.User?.LastName,
								PhoneNumber = complaint?.User?.PhoneNumber,
							};

							var unit = await _db.Units.Where(x => x.User == complaint.User).FirstOrDefaultAsync();

							complaintRequest.UnitNumber = unit?.UnitPrefix + "-" + unit?.UnitFloorNumber + "-" + unit?.UnitNumber;

						}

						if (complaint.ComplaintDocs != null)
						{
							List<ComplaintDocsModel> complaintDocs = new List<ComplaintDocsModel>();

							foreach (var item in complaint.ComplaintDocs)
							{
								ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
								{
									ComplaintDocId = item.ComplaintDocId.ToString(),
									File = ByteString.CopyFrom(item?.File),
									FileName = item?.FileName,
									FileType = item?.FileType
								};
								complaintDocs.Add(complaintDoc);
							}
							complaintRequest.ComplaintDocs.Add(complaintDocs);
						}

						complaintList.Add(complaintRequest);
					}
					obj.Items.AddRange(complaintList);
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
		#region GetAllComplaints
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ComplaintsList> GetFiltterAllComplaints(ComplaintRequest request, ServerCallContext context)
		{
			ComplaintsList obj = new ComplaintsList();
			try
			{
				List<ComplaintRequest> complaintList = new List<ComplaintRequest>();
				DateTime FromDate = DateTime.Parse(request.DateCreated);
				DateTime ToDate = DateTime.Parse(request.DateModified);
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));					
				}

				var complaints = await _db.Complaints.Where(x => x.Residence == residence && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(u => u.User).ToListAsync();

                if (request.Status == StatusModel.Pending)
                {
					 complaints = await _db.Complaints.Where(x => x.Status == (Status)StatusModel.Pending && x.Residence == residence && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(u => u.User).ToListAsync();
				}
				if (request.Status == StatusModel.Processing)
				{
					complaints = await _db.Complaints.Where(x => x.Status == (Status)StatusModel.Processing && x.Residence == residence && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(u => u.User).ToListAsync();
				}
				if (request.Status == StatusModel.Active)
				{
					complaints = await _db.Complaints.Where(x => x.Status == (Status)StatusModel.Active && x.Residence == residence && x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date).Include(u => u.User).ToListAsync();
				}

				if (complaints.Count != 0)
				{
					foreach (var complaint in complaints)
					{
						ComplaintRequest complaintRequest = new ComplaintRequest()
						{
							ComplaintId = complaint.ComplaintId.ToString(),
							Subject = complaint.Subject,
							Message = complaint.Message,
							DateCreated = complaint.DateCreated.ToString(),
							DateModified = complaint.DateModified.ToString(),
							Status = (StatusModel)complaint.Status,
						};


						if (complaint.User != null)
						{
							complaintRequest.User = new UserRequest()
							{
								FirstName = complaint?.User?.FirstName,
								LastName = complaint?.User?.LastName,
								PhoneNumber = complaint?.User?.PhoneNumber,
							};

							var unit = await _db.Units.Where(x => x.User == complaint.User).FirstOrDefaultAsync();

							complaintRequest.UnitNumber = unit?.UnitPrefix + "-" + unit?.UnitFloorNumber + "-" + unit?.UnitNumber;

						}

						if (complaint.ComplaintDocs != null)
						{
							List<ComplaintDocsModel> complaintDocs = new List<ComplaintDocsModel>();

							foreach (var item in complaint.ComplaintDocs)
							{
								ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
								{
									ComplaintDocId = item.ComplaintDocId.ToString(),
									File = ByteString.CopyFrom(item?.File),
									FileName = item?.FileName,
									FileType = item?.FileType
								};
								complaintDocs.Add(complaintDoc);
							}
							complaintRequest.ComplaintDocs.Add(complaintDocs);
						}

						complaintList.Add(complaintRequest);
					}
					obj.Items.AddRange(complaintList);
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

		#region DeleteComplaint
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<ComplaintResponse> DeleteComplaint(ComplaintLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Complaints.Where(x => x.ComplaintId == Guid.Parse(request.ComplaintId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new ComplaintResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				var ComplaintDocs = await _db.ComplaintDocs.Where(x => x.Complaint == ifExists).ToListAsync();
				if (ComplaintDocs.Count != 0)
				{
					_db.ComplaintDocs.RemoveRange(ComplaintDocs);
					await _db.SaveChangesAsync();
				}

				_db.Complaints.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new ComplaintResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ComplaintResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
