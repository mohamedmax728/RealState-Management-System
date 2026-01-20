using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class CommiteeService : RpcCommitee.RpcCommiteeBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public CommiteeService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertCommitee
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<CommiteeResponse> InsertCommitee(CommiteeRequest request, ServerCallContext context)
		{
			try
			{
                #region Commitee Stuff


               RMS.Utility.Models.Commitee.Commitee Commitee = new RMS.Utility.Models.Commitee.Commitee()
				{
					CommiteeId = Guid.NewGuid(),
					 
					ResidenceId = Guid.Parse(request.ResidenceId),
				   Name = request.Name,
				   Unit = request.Unit,
				   Position = request.Position,
				   ContactNumber = request.ContactNumber,				 
					DateCreated = DateTime.Now
				};
				_db.Commitees.Add(Commitee);
				await _db.SaveChangesAsync();

 

				#endregion

				return await Task.FromResult(new CommiteeResponse
				{
					IsOk = true,
					Response = $"Hello,  your Commitee created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new CommiteeResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateCommitee
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<CommiteeResponse> UpdateCommitee(CommiteeRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Commitees.Where(x => x.CommiteeId == Guid.Parse(request.CommiteeId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if (request.Name != null)
						ifExists.Name = request.Name;
					else ifExists.Name = ifExists.Name;
					if (request.Unit != null)
						ifExists.Unit = request.Unit;
					else ifExists.Unit = ifExists.Unit; 
					if (request.Position != null)
						ifExists.Position = request.Position;
					else ifExists.Position = ifExists.Position;
					if (request.ContactNumber != null)
						ifExists.ContactNumber = request.ContactNumber;
					else ifExists.ContactNumber = ifExists.ContactNumber;

					ifExists.DateModified = DateTime.Now;

					_db.Commitees.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new CommiteeResponse
					{
						IsOk = true,
						Response = $"Commitee status updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new CommiteeResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Commitee profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new CommiteeResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetCommiteeById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<CommiteeRequest> GetCommiteeById(CommiteeLookupModel request, ServerCallContext context)
		{
			try
			{
				CommiteeRequest CommiteeRequest = new();
				var ifExists = await _db.Commitees.Where(i => i.CommiteeId == Guid.Parse(request.CommiteeId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					CommiteeRequest.CommiteeId = ifExists.CommiteeId.ToString();				 
					CommiteeRequest.Name = ifExists.Name;
					CommiteeRequest.Unit = ifExists.Unit;
					CommiteeRequest.Position = ifExists.Position;
					CommiteeRequest.ContactNumber = ifExists.ContactNumber;
				 

					 

					return await Task.FromResult(CommiteeRequest);
				}
				else
				{
					CommiteeRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(CommiteeRequest);
				}
			}
			catch (Exception ex)
			{
				CommiteeRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		 

		#region GetAllCommitees
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<CommiteesList> GetAllCommitees(ResCommiteeLookupModel request, ServerCallContext context)
		{
			CommiteesList obj = new CommiteesList();
			try
			{
				List<CommiteeRequest> CommiteeList = new List<CommiteeRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));					
				}

				var Commitees = await _db.Commitees.Where(x => x.ResidenceId == residence!.ResidenceId).ToListAsync();



				if (Commitees.Count != 0)
				{
					foreach (var Commitee in Commitees)
					{
						CommiteeRequest CommiteeRequest = new CommiteeRequest()
						{
							CommiteeId = Commitee.CommiteeId.ToString(),
							Name = Commitee.Name,
						    Unit = Commitee.Unit,
						    Position = Commitee.Position,
						ContactNumber = Commitee.ContactNumber,
						 
					 
						}; 

						CommiteeList.Add(CommiteeRequest);
					}
					obj.Items.AddRange(CommiteeList);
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

		#region DeleteCommitee
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<CommiteeResponse> DeleteCommitee(CommiteeLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Commitees.Where(x => x.CommiteeId == Guid.Parse(request.CommiteeId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new CommiteeResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				 

				_db.Commitees.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new CommiteeResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new CommiteeResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
