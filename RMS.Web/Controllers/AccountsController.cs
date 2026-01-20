using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using RMS.Web.Utility;
using System.IO;

namespace RMS.Web.Controllers
{
	public class AccountsController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status,Guid uId)
		{
			AccountsVM accounts = new AccountsVM();

			 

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

			 
			if (uId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findaccountsById = new RpcAccounts.RpcAccountsClient(channel);
						var input = new UnitAccountsRequest { UnitId = uId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var result = await findaccountsById.GetUnitAccountsByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (result.Error == null)
						{
							ViewBag.result = result;
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = result.Error.Message });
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
			
			return View(accounts);
		}

		[HttpPost]
		public async Task<IActionResult> Add(AccountsVM accountsVM)
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.AMenuActiveA = "active";
			#endregion

			List<UserRequest> users = new List<UserRequest>();

			var loggedInUserId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (accountsVM.AccountsId == Guid.Empty)
				{

					AccountsRequest request = new AccountsRequest()
					{
						CreatedByUserId = loggedInUserId?.ToString(),
						ResidenceId = residenceId?.ToString(),
						FeeTitle = accountsVM.FeeTitle,
						Fees = accountsVM.Fees,
						Description = accountsVM.Description,
						Repeat = accountsVM.Repeat != null ? accountsVM.Repeat :"0",
						SendDate = accountsVM.SendDate != null ? accountsVM.SendDate : "0",
						UnitId = accountsVM.UnitId.ToString(),
						PaymentStatus = (PaymentStatusModel)accountsVM.PaymentStatus,
						PaymentFor = (BillModel)accountsVM.PaymentFor,
					};

                    if (accountsVM.PaymentProof != null)
                    {
						using (var stream = new MemoryStream())
						{
							await accountsVM.PaymentProof.CopyToAsync(stream);
							request.PaymentProof = ByteString.CopyFrom(stream.ToArray());
						}
					}
                     

                    string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addAccounts = new RpcAccounts.RpcAccountsClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addAccounts.InsertAccountsAsync(request, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Success", Status = Status, uId = accountsVM.UnitId.ToString() });
						}
						else
						{
							Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
							IsOk = reply.IsOk;
							return RedirectToAction("List", new { msg = "Invalid", Status = Status, uId = accountsVM.UnitId.ToString() });
						}
					}
				}
				else
				{

					AccountsRequest request = new AccountsRequest()
					{
						AccountsId = accountsVM.AccountsId.ToString(),
						CreatedByUserId = loggedInUserId?.ToString(),
						FeeTitle = accountsVM.FeeTitle,
						Fees = accountsVM.Fees,
						Description = accountsVM.Description,
						PaymentStatus = (PaymentStatusModel)accountsVM.PaymentStatus,
					};

					//if (accountsVM.Users != null)
					//{
					//	foreach (var item in accountsVM.Users)
					//	{
					//		users.Add(new UserRequest() { UserId = item.ToString() });
					//	}
					//}

					//request.UsersList.AddRange(users);

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addAccounts = new RpcAccounts.RpcAccountsClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addAccounts.UpdateAccountsAsync(request, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("List", new { msg = "Update", Status = Status, uId = accountsVM.UnitId.ToString() });
						}
						else
						{
							Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Invalid", Status = Status, uId = accountsVM.UnitId.ToString() });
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

				return RedirectToAction("Add", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}

		[HttpPost]
		public async Task<IActionResult> AdminUpdatestatus(AccountsVM accountsVM)
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.AMenuActiveA = "active";
			#endregion

			List<UserRequest> users = new List<UserRequest>();

			var loggedInUserId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{

				AccountsRequest request = new AccountsRequest()
				{


					AccountsId = accountsVM.AccountsId.ToString(),
					AdminpaymentStatus = (AdminpaymentStatusModel)accountsVM.VerifiedAdminStatus,

				};



				request.UsersList.AddRange(users);

				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var addAccounts = new RpcAccounts.RpcAccountsClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await addAccounts.AdminStatusUpdateAccountsAsync(request, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("AccountList", new { msg = "Update", Status = Status, uId = accountsVM.UnitId.ToString() });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("AccountList", new { msg = "Invalid", Status = Status, uId = accountsVM.UnitId.ToString() });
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

				return RedirectToAction("Add", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}

		[HttpPost]
		public async Task<IActionResult> Updatestatus(AccountsVM accountsVM)
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.AMenuActiveA = "active";
			#endregion

			List<UserRequest> users = new List<UserRequest>();

			var loggedInUserId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				 
					AccountsRequest request = new AccountsRequest()
					{
						 
						UnitId = accountsVM.UnitId.ToString(),
						AccountsId = accountsVM.AccountsId.ToString(),
						 
					};

					 

					request.UsersList.AddRange(users);

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addAccounts = new RpcAccounts.RpcAccountsClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addAccounts.StatusUpdateAccountsAsync(request, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Update", Status = Status, uId = accountsVM.UnitId.ToString() });
						}
						else
						{
							Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Invalid", Status = Status, uId = accountsVM.UnitId.ToString() });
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

				return RedirectToAction("Add", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllAccounts
		[HttpGet]
		public async Task<IActionResult> AccountList(string msg, string Status)
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.AMenuActiveAL = "active";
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
					var allAccounts = new RpcAccounts.RpcAccountsClient(channel);
					var input = new ResidenceAccountsLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var accountsList = await allAccounts.GetUnitAllAccountsAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.accountsList = accountsList;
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

				return RedirectToAction("List", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllAccounts
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status, DateTime FromDate, DateTime ToDate, Bill PaymentFor, PaymentStatus PaymentStatus)
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.AMenuActiveL = "active";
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
				AccountsVM accountsVM = new AccountsVM();
				if (FromDate.Year == 0001)
				{
					accountsVM.FromDate = DateTime.Now;

				}
				if (ToDate.Year == 0001)
				{
					accountsVM.ToDate = DateTime.Now;

				}
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allAccounts = new RpcAccounts.RpcAccountsClient(channel);
					var input = new ResidenceAccountsLookupModel();
					input.DateCreated = FromDate.ToString();
					input.DateModified = ToDate.ToString();
					input.ResidenceId = residenceId?.ToString();
					input.PaymentFor = (BillModel)PaymentFor;
					input.PaymentStatus = (PaymentStatusModel)PaymentStatus;
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var accountsList = await allAccounts.GetAllAccountsAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.accountsList = accountsList;

					
					accountsVM.PaymentFor = PaymentFor;
					accountsVM.PaymentStatus = PaymentStatus;

					return View(accountsVM);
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

				return RedirectToAction("List", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region DeleteAccounts
		[HttpGet]
		public async Task<IActionResult> DeleteAccounts(Guid aId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcAccounts.RpcAccountsClient(channel);
					var input = new AccountsLookupModel { AccountsId = aId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteAccountsAsync(input, headers);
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

				return RedirectToAction("List", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion

		#region ViewUnit
		[HttpGet]
		public async Task<IActionResult> ViewSoldUnit()
		{
			#region MenuTab
			ViewBag.ATabExpand = "is-expanded";
			ViewBag.UnMenuActiveUL = "active";
			#endregion 

			#region GetResidence
			try
			{
				var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var getUnitsById = new RpcUnit.RpcUnitClient(channel);
					var data = new ResidentUnitListLookupModel();
					data.ResidentId = residenceId!.ToString();
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var units = await getUnitsById.GetSoldUnitListAsync(data, headers);
					await channel.ShutdownAsync();
					ViewBag.unitInfo = units;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.unitInfo = ex.Status.StatusCode;
			}
			#endregion

			return View();
		}
		#endregion

	}


}
