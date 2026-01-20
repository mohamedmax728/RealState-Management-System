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
	public class InquiryService : RpcInquiry.RpcInquiryBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public InquiryService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertInquiry
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<InquiryResponse> InsertInquiry(InquiryRequest request, ServerCallContext context)
		{
			try
			{
                #region Inquiry Stuff


               RMS.Utility.Models.Inquiry.Inquiry Inquiry = new RMS.Utility.Models.Inquiry.Inquiry()
				{
					InquiryId = Guid.NewGuid(),
					 
					ResidenceId = Guid.Parse(request.ResidenceId),
					Question = request.Subject,
					Answer = request.Message,
					Status = (Status)request.Status,
					DateCreated = DateTime.Now
				};
				_db.Inquirys.Add(Inquiry);
				await _db.SaveChangesAsync();

 

				#endregion

				return await Task.FromResult(new InquiryResponse
				{
					IsOk = true,
					Response = $"Hello,  your Inquiry created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new InquiryResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateInquiry
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<InquiryResponse> UpdateInquiry(InquiryRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Inquirys.Where(x => x.InquiryId == Guid.Parse(request.InquiryId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					ifExists.DateModified = DateTime.Now;

					_db.Inquirys.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new InquiryResponse
					{
						IsOk = true,
						Response = $"Inquiry status updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new InquiryResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Inquiry profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new InquiryResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetInquiryById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<InquiryRequest> GetInquiryById(InquiryLookupModel request, ServerCallContext context)
		{
			try
			{
				InquiryRequest InquiryRequest = new();
				var ifExists = await _db.Inquirys.Where(i => i.InquiryId == Guid.Parse(request.InquiryId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					InquiryRequest.InquiryId = ifExists.InquiryId.ToString();
					InquiryRequest.Subject = ifExists.Question;
					InquiryRequest.Message = ifExists.Answer;
					InquiryRequest.Status = (StatusModel)ifExists.Status;

					 

					return await Task.FromResult(InquiryRequest);
				}
				else
				{
					InquiryRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(InquiryRequest);
				}
			}
			catch (Exception ex)
			{
				InquiryRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		 

		#region GetAllInquirys
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<InquirysList> GetAllInquirys(ResInquiryLookupModel request, ServerCallContext context)
		{
			InquirysList obj = new InquirysList();
			try
			{
				List<InquiryRequest> InquiryList = new List<InquiryRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));					
				}

				var Inquirys = await _db.Inquirys.Where(x => x.ResidenceId == residence!.ResidenceId).ToListAsync();



				if (Inquirys.Count != 0)
				{
					foreach (var Inquiry in Inquirys)
					{
						InquiryRequest InquiryRequest = new InquiryRequest()
						{
							InquiryId = Inquiry.InquiryId.ToString(),
							Subject = Inquiry.Question,
							Message = Inquiry.Answer,
							Status = (StatusModel)Inquiry.Status,
						};


						 

						 

						InquiryList.Add(InquiryRequest);
					}
					obj.Items.AddRange(InquiryList);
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

		#region DeleteInquiry
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<InquiryResponse> DeleteInquiry(InquiryLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Inquirys.Where(x => x.InquiryId == Guid.Parse(request.InquiryId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new InquiryResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				 

				_db.Inquirys.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new InquiryResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new InquiryResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
