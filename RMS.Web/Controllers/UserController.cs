using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using System.Data;
using Gender = RMS.Utility.Models.Gender;
using Nationality = RMS.Utility.Models.Nationality;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
	public class UserController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status, Guid uId)
		{
			UserVM userVM = new UserVM();

			var sessRole = HttpContext.Session.GetObject(Session.Role);
			ViewBag.Role = sessRole?.ToString();
			ViewBag.ResidenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			#region MenuTab
			ViewBag.UTabExpand = "is-expanded";
			ViewBag.UMenuActiveA = "active";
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

			#region GetRecidenceList
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var recidence = new RpcResidence.RpcResidenceClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var residenceList = await recidence.GetAllResidencesAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.residenceList = residenceList;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.userLists = ex.Status.StatusCode;
			}
			#endregion

			if (uId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findUserById = new RpcUser.RpcUserClient(channel);
						var input = new UserLookupModel { UserId = uId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var user = await findUserById.GetUserByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (user.Error == null)
						{
							userVM.UserId = Guid.Parse(user.UserId);
							userVM.FirstName = user.FirstName;
							userVM.LastName = user.LastName;
							userVM.Email = user.Email;
							userVM.NRIC = user.NRIC;
							userVM.Passport = user.Passport;
							userVM.PhoneNumber = user.PhoneNumber;
							userVM.Status = (Status)user.Status;
							userVM.DOB = user.DOB;
							userVM.Gender = (Gender)user.Gender;
							userVM.Nationality = (Nationality)user.Nationality;
							userVM.Occupation = user.Occupation;
							userVM.BankName = user.BankName;
							userVM.AccountNumber = user.AccountNumber;
							userVM.AccountHolderName = user.AccountHolderName;
							userVM.ParkingLotNo = user.ParkingLotNo;

							userVM.ResidenceId = Guid.Parse(user.ResidenceId);
							userVM.ResidenceName = user.ResidenceName;



							List<AccountRole> roles = new List<AccountRole>();
							if (user.Role != null)
							{
								foreach (var role in user.Role)
								{
									roles.Add((AccountRole)role);
								}
								userVM.Role = roles;
							}
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = user.Error.Message });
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
			
			return View(userVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(UserVM userVM)
		{
			#region MenuTab
			ViewBag.UTabExpand = "is-expanded";
			ViewBag.UMenuActiveA = "active";
			#endregion


			try
			{
				if (userVM.UserId == Guid.Empty)
				{
					string IPAddress = GetIpAddress.GetLocalIPAddress();
					string HostName = GetIpAddress.GetHostName();
					var userId = HttpContext.Session.GetObject(Session.Id);
					//var userId = "1234567890"; // for registration purpose

					UserRequest userRequest = new UserRequest()
					{
						FirstName = userVM.FirstName,
						LastName = userVM.LastName,
						DOB = userVM.DOB,
						Email = userVM.Email,
						Occupation = userVM.Occupation,
						Nationality = (NationalityModel)userVM.Nationality,
						Gender = (GenderModel)userVM.Gender,
						NRIC = userVM.NRIC,
						Passport = userVM.Passport,
						PhoneNumber = userVM.PhoneNumber,
						CreatedBy = userId?.ToString(),
						BankName = userVM.BankName,
						AccountHolderName = userVM.AccountHolderName,
						AccountNumber = userVM.AccountNumber,
						RegisteredIP = IPAddress,
						RegisteredHostName = HostName,
						Terms = userVM.Terms,
						ResidenceId = userVM.ResidenceId.ToString(),
						ParkingLotNo = userVM.ParkingLotNo,
					};

					if (userVM.Role != null)
						foreach (var role in userVM.Role)
						{
							userRequest.Role.Add((AccountRoleModel)role);
						}

					if (userVM.ProfilePicture != null)
						using (var stream = new MemoryStream())
						{
							await userVM.ProfilePicture.CopyToAsync(stream);
							userRequest.ProfilePicture = ByteString.CopyFrom(stream.ToArray());
						}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addUser = new RpcUser.RpcUserClient(channel);
						var reply = await addUser.InsertUserAsync(userRequest);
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
					string IPAddress = GetIpAddress.GetLocalIPAddress();
					string HostName = GetIpAddress.GetHostName();
					var userId = HttpContext.Session.GetObject(Session.Id);

					UserRequest userRequest = new UserRequest()
					{
						UserId = userVM.UserId.ToString(),
						FirstName = userVM.FirstName,
						LastName = userVM.LastName,
						DOB = userVM.DOB,
						Email = userVM.Email,
						Occupation = userVM.Occupation,
						Nationality = (NationalityModel)userVM.Nationality,
						Gender = (GenderModel)userVM.Gender,
						Status = (StatusModel)userVM.Status,
						NRIC = userVM.NRIC,
						Passport = userVM.Passport,
						PhoneNumber = userVM.PhoneNumber,
						ModifiedBy = userId?.ToString(),
						BankName = userVM.BankName,
						AccountHolderName = userVM.AccountHolderName,
						AccountNumber = userVM.AccountNumber,
						ModifiedIP = IPAddress,
						ModifiedHostName = HostName,
						Terms = userVM.Terms,
						ResidenceId = userVM.ResidenceId.ToString(),
						ParkingLotNo = userVM.ParkingLotNo,
					};

					if (userVM.Role != null)
						foreach (var role in userVM.Role)
						{
							userRequest.Role.Add((AccountRoleModel)role);
						}

					if (userVM.ProfilePicture != null)
						using (var stream = new MemoryStream())
						{
							await userVM.ProfilePicture.CopyToAsync(stream);
							userRequest.ProfilePicture = ByteString.CopyFrom(stream.ToArray());
						}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addUser = new RpcUser.RpcUserClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addUser.UpdateUserAsync(userRequest, headers);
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

				return RedirectToAction("Add", "User", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllUsers
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status)
		{
			#region MenuTab
			ViewBag.UTabExpand = "is-expanded";
			ViewBag.UMenuActiveL = "active";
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

			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
					var role = HttpContext.Session.GetObject(Session.Role);
					var allUser = new RpcUser.RpcUserClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var userList = await allUser.GetAllUsersAsync(empty, headers);
					await channel.ShutdownAsync();

					ViewBag.userLists = userList;
					ViewBag.ResidenceId = residenceId?.ToString();
					ViewBag.role = role?.ToString();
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

				return RedirectToAction("List", "User", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region DeleteUser
		[HttpGet]
		public async Task<IActionResult> DeleteUser(Guid id)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcUser.RpcUserClient(channel);
					var input = new UserLookupModel { UserId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteUserAsync(input, headers);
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

				return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
	}
}
