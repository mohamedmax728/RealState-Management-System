using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using RMS.Web.Utility;

namespace RMS.Web.Controllers
{
	public class FacilityBookingController : Controller
	{
		#region Private Properties

		#region Connection
		HttpConnect httpConnect = new HttpConnect();
		#endregion

		#region GetSessionData
		private object GetSessionData()
		{
			var accessToken = HttpContext.Session.GetObject(Session.AccessToken);
			ViewBag.Refreshtoken = HttpContext.Session.GetObject(Session.RefreshToken);
			if (accessToken != null)
				return accessToken;
			else
				return RedirectToAction("SignIn", "Authentication");
		}
		#endregion

		#endregion

		#region GetAllFacilityBooking
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status, DateTime FromDate, DateTime ToDate, Guid UserId, Guid FacilityId, StatusModel ListStatus, bool byFilter)
		{
			#region MenuTab
			ViewBag.FBTabExpand = "is-expanded";
			ViewBag.FBMenuActiveL = "active";
			#endregion

			#region AlertMessage
			if (msg != null)
			{
				switch (msg)
				{
					case ("Success"):
						TempData["Success"] = Status;
						break;

					case ("Update"):
						TempData["Update"] = Status;
						break;

					case ("Delete"):
						TempData["Delete"] = Status;
						break;

					case ("Invalid"):
						TempData["Invalid"] = Status;
						break;
				}
			}
			#endregion

			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{

				FacilityBookingVM checkpointVM = new FacilityBookingVM();


				//AllFacility

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allFacility = new RpcFacility.RpcFacilityClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var facilityList = await allFacility.GetAllFacilitiesAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.facilityLists = facilityList;
					 
				}
				//AllUsers

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allUsers = new RpcUser.RpcUserClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var usersList = await allUsers.GetAllUsersAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.usersList = usersList;
				}


				if (FromDate.Year == 0001)
				{
					checkpointVM.FromDate = DateTime.Now;

				}
				if (ToDate.Year == 0001)
				{
					checkpointVM.ToDate = DateTime.Now;

				}
				checkpointVM.UserId = UserId;
				checkpointVM.FacilityId = FacilityId;
				checkpointVM.Status = (RMS.Utility.Models.Status)ListStatus;

				if (byFilter)
                {
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allFacilityBooking = new RpcFacilityBooking.RpcFacilityBookingClient(channel);					 
						var input = new FacilityBookingRequest();
						input.ResidenceId = residenceId?.ToString();
						input.Status = ListStatus;
						input.UserId = UserId.ToString();
						input.FacilityId = FacilityId.ToString();
						input.DateCreated = FromDate.ToString();
						input.DateModified = ToDate.ToString();
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var FacilityBookingList = await allFacilityBooking.GetAllFillterFacilityBookingsAsync(input, headers);
						await channel.ShutdownAsync();
						ViewBag.FacilityBookingList = FacilityBookingList;
						return View(checkpointVM);
					}

				}
                else
                {
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allFacilityBooking = new RpcFacilityBooking.RpcFacilityBookingClient(channel);
						var input = new FacilityBookingRequest();
						input.ResidenceId = residenceId?.ToString();
						input.Status = StatusModel.Pending;
						input.UserId = UserId.ToString();
						input.FacilityId = FacilityId.ToString();
						input.DateCreated = FromDate.ToString();
						input.DateModified = ToDate.ToString();
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var FacilityBookingList = await allFacilityBooking.GetAllFillterFacilityBookingsAsync(input, headers);
						await channel.ShutdownAsync();
						ViewBag.FacilityBookingList = FacilityBookingList;
						return View(checkpointVM);
					}

				}

               
			}
			catch (RpcException ex)
			{
				if (ex.Status.StatusCode == Grpc.Core.StatusCode.PermissionDenied)
					return RedirectToAction("PermissionDenied", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unknown)
					return RedirectToAction("Unknown", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unauthenticated)
					return RedirectToAction("Unauthenticated", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				return RedirectToAction("List", "FacilityBooking", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion


		#region StatusUpdateFacilityBooking
		[HttpGet]
		public async Task<IActionResult> StatusUpdateFacilityBooking(Guid fbId, RMS.Utility.Models.Status status)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcFacilityBooking.RpcFacilityBookingClient(channel);
					var input = new FacilityBookingRequest { FacilityBookingId = fbId.ToString(), Status = (StatusModel)status };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.StatusUpdateFacilityBookingAsync(input, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("List", new { msg = "Success", Status = Status });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("List", new { msg = "Invalid", Status = Status });
					}
				}

			}
			catch (RpcException ex)
			{
				if (ex.Status.StatusCode == Grpc.Core.StatusCode.PermissionDenied)
					return RedirectToAction("PermissionDenied", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unknown)
					return RedirectToAction("Unknown", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unauthenticated)
					return RedirectToAction("Unauthenticated", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				return RedirectToAction("List", "FacilityBooking", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
		#region DeleteFacilityBooking
		[HttpGet]
		public async Task<IActionResult> DeleteFacilityBooking(Guid fbId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcFacilityBooking.RpcFacilityBookingClient(channel);
					var input = new FacilityBookingLookupModel { FacilityBookingId = fbId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteFacilityBookingAsync(input, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("List", new { msg = "Delete", Status = Status });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("List", new { msg = "Invalid", Status = Status });
					}
				}

			}
			catch (RpcException ex)
			{
				if (ex.Status.StatusCode == Grpc.Core.StatusCode.PermissionDenied)
					return RedirectToAction("PermissionDenied", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unknown)
					return RedirectToAction("Unknown", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unauthenticated)
					return RedirectToAction("Unauthenticated", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				return RedirectToAction("List", "FacilityBooking", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion

	}
}
