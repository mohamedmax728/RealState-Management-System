using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using RMS.WEB;
using Status = RMS.Utility.Models.Status;


namespace RMS.Web.Controllers
{
	public class InquiryController : Controller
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

		#region Insert
		[HttpGet]
		public async Task<IActionResult> Add(string msg, string Status, Guid cId)
		{
            RMS.Utility.Models.Inquiry.InquiryVM InquiryVM = new RMS.Utility.Models.Inquiry.InquiryVM();

			#region MenuTab
			ViewBag.EnTabExpand = "is-expanded";
			ViewBag.EnMenuActiveA = "active";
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

			if (cId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findInquiryById = new RpcInquiry.RpcInquiryClient(channel);
						var input = new InquiryLookupModel { InquiryId = cId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var Inquiry = await findInquiryById.GetInquiryByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (Inquiry.Error == null)
						{
							InquiryVM.InquiryId = Guid.Parse(Inquiry.InquiryId);
							InquiryVM.Question = Inquiry.Subject;
							InquiryVM.Answer = Inquiry.Message;
							 
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = Inquiry.Error.Message });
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

					return RedirectToAction("List", "User", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
				}

			}

			return View(InquiryVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(RMS.Utility.Models.Inquiry.InquiryVM InquiryVM)
		{
			#region MenuTab
			ViewBag.CTabExpand = "is-expanded";
			ViewBag.CMenuActiveA = "active";
			#endregion

			var userId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (InquiryVM.InquiryId == Guid.Empty)
				{

					InquiryRequest InquiryRequest = new InquiryRequest()
					{
						Subject = InquiryVM.Question,
						Message = InquiryVM.Answer,
						Status = StatusModel.Finished,
						ResidenceId = residenceId?.ToString(),
					 
					};

					 
					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addInquiry = new RpcInquiry.RpcInquiryClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addInquiry.InsertInquiryAsync(InquiryRequest, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Success", Status = Status });
						}
						else
						{
							Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
							IsOk = reply.IsOk;
							return RedirectToAction("List", new { msg = "Invalid", Status = Status });
						}
					}
				}
				else
				{

					InquiryRequest InquiryRequest = new InquiryRequest()
					{
						InquiryId = InquiryVM.InquiryId.ToString(),
						Subject = InquiryVM.Question,
						Message = InquiryVM.Answer,
						Status = (StatusModel)InquiryVM.Status
					};

					 

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var updateInquiry = new RpcInquiry.RpcInquiryClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await updateInquiry.UpdateInquiryAsync(InquiryRequest, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("List", new { msg = "Update", Status = Status });
						}
						else
						{
							Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Invalid", Status = Status });
						}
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

				return RedirectToAction("Add", "Inquiry", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllInquiry
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status)
		{
			#region MenuTab
			ViewBag.EnTabExpand = "is-expanded";
			ViewBag.EnMenuActiveL = "active";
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
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allInquiry = new RpcInquiry.RpcInquiryClient(channel);
					var input = new ResInquiryLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var InquiryList = await allInquiry.GetAllInquirysAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.InquiryList = InquiryList;
					return View();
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

				return RedirectToAction("List", "Inquiry", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

	 

		#region DeleteInquiry
		[HttpGet]
		public async Task<IActionResult> DeleteInquiry(Guid cId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcInquiry.RpcInquiryClient(channel);
					var input = new InquiryLookupModel { InquiryId = cId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteInquiryAsync(input, headers);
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

				return RedirectToAction("List", "Inquiry", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
	}
}
