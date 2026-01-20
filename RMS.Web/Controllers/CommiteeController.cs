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
	public class CommiteeController : Controller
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
            RMS.Utility.Models.Commitee.CommiteeVM CommiteeVM = new RMS.Utility.Models.Commitee.CommiteeVM();

			#region MenuTab
			ViewBag.COMTabExpand = "is-expanded";
			ViewBag.COMMenuActiveA = "active";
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
						var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
						var findCommiteeById = new RpcCommitee.RpcCommiteeClient(channel);
						var input = new CommiteeLookupModel { CommiteeId = cId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var Commitee = await findCommiteeById.GetCommiteeByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (Commitee.Error == null)
						{
							CommiteeVM.CommiteeId = Guid.Parse(Commitee.CommiteeId);
							CommiteeVM.ResidenceId = Guid.Parse(residenceId.ToString());
							CommiteeVM.Name = Commitee.Name;
							CommiteeVM.Unit = Commitee.Unit;
							CommiteeVM.Position = Commitee.Position;
							CommiteeVM.ContactNumber = Commitee.ContactNumber;
							 
						}
						else
						{
							return RedirectToAction("List", "Commitee", new { msg = "Invalid", Status = Commitee.Error.Message });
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

			return View(CommiteeVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(RMS.Utility.Models.Commitee.CommiteeVM CommiteeVM)
		{
			#region MenuTab
			ViewBag.CTabExpand = "is-expanded";
			ViewBag.CMenuActiveA = "active";
			#endregion

			var userId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (CommiteeVM.CommiteeId == Guid.Empty)
				{

					CommiteeRequest CommiteeRequest = new CommiteeRequest()
					{
						 
						Name = CommiteeVM.Name,
						Unit = CommiteeVM.Unit,
						Position = CommiteeVM.Position,
						ContactNumber = CommiteeVM.ContactNumber,						 
						ResidenceId = residenceId?.ToString(),
					 
					};

					 
					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addCommitee = new RpcCommitee.RpcCommiteeClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addCommitee.InsertCommiteeAsync(CommiteeRequest, headers);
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

					CommiteeRequest CommiteeRequest = new CommiteeRequest()
					{
						CommiteeId = CommiteeVM.CommiteeId.ToString(),
						Name = CommiteeVM.Name,
						Unit = CommiteeVM.Unit,
						Position = CommiteeVM.Position,
						ContactNumber = CommiteeVM.ContactNumber,					 
						ResidenceId = residenceId?.ToString(),
					};

					 

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var updateCommitee = new RpcCommitee.RpcCommiteeClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await updateCommitee.UpdateCommiteeAsync(CommiteeRequest, headers);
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

				return RedirectToAction("Add", "Commitee", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllCommitee
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status)
		{
			#region MenuTab
			ViewBag.COMTabExpand = "is-expanded";
			ViewBag.COMMenuActiveL = "active";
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
					var allCommitee = new RpcCommitee.RpcCommiteeClient(channel);
					var input = new ResCommiteeLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var CommiteeList = await allCommitee.GetAllCommiteesAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.CommiteeList = CommiteeList;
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

				return RedirectToAction("List", "Commitee", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

	 

		#region DeleteCommitee
		[HttpGet]
		public async Task<IActionResult> DeleteCommitee(Guid cId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcCommitee.RpcCommiteeClient(channel);
					var input = new CommiteeLookupModel { CommiteeId = cId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteCommiteeAsync(input, headers);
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

				return RedirectToAction("List", "Commitee", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
	}
}
