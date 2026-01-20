using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;

namespace RMS.Web.Controllers
{
	public class UnitController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveA = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allResidence = new RpcResidence.RpcResidenceClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var residenceList = await allResidence.GetAllResidencesAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.residenceLists = residenceList;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.residenceLists = ex.Status.StatusCode;
			}
			#endregion

			return View();
		}

		[HttpGet]
		public async Task<IActionResult> View(string msg, string Status, Guid rId)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveA = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findResidenceById = new RpcResidence.RpcResidenceClient(channel);
					var input = new ResidenceLookupModel { ResidenceId = rId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var residence = await findResidenceById.GetResidenceByIdAsync(input, headers);
					await channel.ShutdownAsync();
					if (residence != null)
					{
						var activeBuilding = residence.ResBuilding.Where(x => x.Status == StatusModel.Active && x.IsUnitCreated == false).Count();
						if (activeBuilding <= 0)
						{
							return RedirectToAction("Add", "Unit", new { msg = "Success", Status = Status });
						}
					}
					ViewBag.residenceInfo = residence;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.residenceLists = ex.Status.StatusCode;
			}
			#endregion

			return View();
		}

		[HttpPost]
		public async Task<IActionResult> View(GetUnits model)
		{
			try
			{
				UnitRequestList unitRequestList = new UnitRequestList();
				unitRequestList.BuildingId = model.BuildingId.ToString();

				//string bb = "aaaaa-bbbbb-ccccc_ddddd_eeeee";
				//var items = bb.Split('-', '_');

				if (model.Units != null)
				{
					foreach (var item in model.Units)
					{
						var split = item.Split('-');
						UnitRequest unitRequest = new()
						{
							UnitPrefix = split[0],
							UnitFloorNumber = split[1],
							UnitNumber = split[2],
							//UnitFloorNumber = Convert.ToInt32(split[1]),
							//UnitNumber = Convert.ToInt32(split[2]),
							UnitStatus = UnitStatusModel.UnSold
						};
						unitRequestList.Items.Add(unitRequest);
					}
				}

				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var addUnit = new RpcUnit.RpcUnitClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await addUnit.InsertUnitAsync(unitRequestList, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						//return RedirectToAction("Add", new { msg = "Success", Status = Status });
						return Json(new { redirectUrl = Url.Action("View", "Unit", new { msg = "Success", Status = Status, rId = model.ResidenceId }) });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						//return RedirectToAction("List", new { msg = "Invalid", Status = Status });
						return Json(new { redirectUrl = Url.Action("View", "Unit", new { msg = "Invalid", Status = Status, rId = model.ResidenceId }) });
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

				return RedirectToAction("Add", "Facility", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}

		// Temporary Model for Ajax Call
		public class GetUnits
		{
			public string[]? Units { get; set; }
			public Guid BuildingId { get; set; }
			public Guid ResidenceId { get; set; }
		}
		#endregion

		#region Edit
		[HttpGet]
		public async Task<IActionResult> Edit(string msg, string Status, Guid uId, Guid bId, string? fromRequest)
		{
			UnitVM unitVM = new UnitVM();
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveL = "active";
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

			#region GetUserList
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allUser = new RpcUser.RpcUserClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var userList = await allUser.GetAllUsersAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.userLists = userList;
					ViewBag.BId = bId;
					ViewBag.fromRequest = fromRequest;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.userLists = ex.Status.StatusCode;
			}
			#endregion
			#region GetUserList
			try
			{
				var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allUser = new RpcResidence.RpcResidenceClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var data = new ResidenceLookupModel();
					data.ResidenceId = residenceId!.ToString();
					var userList = await allUser.GetResidenceAvailableParkingListForuserByIdAsync(data, headers);
					await channel.ShutdownAsync();
					ViewBag.userParkingLists = userList;
					 
				}
			}
			catch (RpcException ex)
			{
				ViewBag.userLists = ex.Status.StatusCode;
			}
			#endregion

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var editUnit = new RpcUnit.RpcUnitClient(channel);
					var input = new UnitLookupModel { UnitId = uId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var unit = await editUnit.GetUnitByIdAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.unit = unit;

					if (unit.Error == null)
					{
						unitVM.UnitId = Guid.Parse(unit.UnitId);
						if (unit.UserId != "")
							unitVM.UserId = Guid.Parse(unit.UserId);
						unitVM.UnitPrefix = unit.UnitPrefix;
						unitVM.UnitFloorNumber = unit.UnitFloorNumber;
						unitVM.UnitNumber = unit.UnitNumber;
						unitVM.IsPrimary = unit.IsPrimary;
						unitVM.UnitRole = (UnitRole)unit.UnitRole;
						unitVM.UnitFurnishType = (UnitFurnishType)unit.UnitFurnishType;
						unitVM.UnitType = (UnitType)unit.UnitType;
						if (unitVM.UnitType == UnitType.LeaseHold)
						{
							unitVM.LeaseFrom = Convert.ToDateTime(unit.LeaseFrom);
							unitVM.LeaseTo = Convert.ToDateTime(unit.LeaseTo);
						}
						unitVM.UnitPrice = unit.UnitPrice;
						unitVM.NumberOfBedRoom = unit.NumberOfBedRoom;
						unitVM.NumberOfBathroom = unit.NumberOfBathroom;
						unitVM.Description = unit.Description;
						unitVM.UnitStatus = (UnitStatus)unit.UnitStatus;
						unitVM.UnitSoldDate = Convert.ToDateTime(unit.UnitSoldDate);
					}
					else
					{
						return RedirectToAction("List", "Unit", new { msg = "Invalid", Status = unit.Error.Message });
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

				return RedirectToAction("List", "Unit", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
			#endregion

			return View(unitVM);
		}

		[HttpPost]
		public async Task<IActionResult> Edit(UnitVM unit)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveL = "active";
			#endregion

			try
			{
				UnitRequest unitRequest = new UnitRequest()
				{
					UnitId = unit.UnitId.ToString(),
					UserId = unit.UserId.ToString(),
					BuildingId = unit.BuildingId.ToString(),
					UnitNumber = unit.UnitNumber,
					IsPrimary = unit.IsPrimary,
					UnitRole = (UnitRoleModel)unit.UnitRole,
					UnitFurnishType = (UnitFurnishTypeModel)unit.UnitFurnishType,
					UnitType = (UnitTypeModel)unit.UnitType,
					UnitStatus = (UnitStatusModel)unit.UnitStatus,
					LeaseFrom = unit.LeaseFrom.ToString(),
					LeaseTo = unit.LeaseTo.ToString(),
					UnitPrice = unit.UnitPrice,
					NumberOfBathroom = unit.NumberOfBathroom,
					NumberOfBedRoom = unit.NumberOfBedRoom,
					Description = unit.Description,
					UnitSoldDate = Convert.ToString(unit.UnitSoldDate),
				};

				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var updateUnit = new RpcUnit.RpcUnitClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await updateUnit.UpdateUnitAsync(unitRequest, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						if (unit.FromRequest == "yes")
						{
							return RedirectToAction("Add", "Accounts", new { uId = unit.UnitId });
						}
						return RedirectToAction("ViewUnit", new { msg = "Update", Status = Status, bId = unit.BuildingId });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("ViewUnit", new { msg = "Invalid", Status = Status, bId = unit.BuildingId });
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

				return RedirectToAction("ViewUnit", "Unit", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error.", bId = unit.BuildingId });
			}
		}
		#endregion

		#region GetAllUnits
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveL = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
					var role = HttpContext.Session.GetObject(Session.Role);
					var allResidence = new RpcResidence.RpcResidenceClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var residenceList = await allResidence.GetAllResidencesAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.residenceLists = residenceList;
					ViewBag.ResidenceId = residenceId?.ToString();
					ViewBag.role = role?.ToString();
				}
			}
			catch (RpcException ex)
			{
				ViewBag.residenceLists = ex.Status.StatusCode;
			}
			#endregion

			return View();
		}

		[HttpGet]
		public async Task<IActionResult> ViewBuilding(string msg, string Status, Guid rId)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveL = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findResidenceById = new RpcResidence.RpcResidenceClient(channel);
					var input = new ResidenceLookupModel { ResidenceId = rId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var residence = await findResidenceById.GetResidenceByIdAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.residenceInfo = residence;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.residenceLists = ex.Status.StatusCode;
			}
			#endregion

			return View();
		}

		[HttpGet]
		public async Task<IActionResult> ViewUnit(string msg, string Status, Guid bId)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveL = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var getUnitsById = new RpcUnit.RpcUnitClient(channel);
					var input = new UnitListLookupModel { BuildingId = bId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var units = await getUnitsById.GetUnitListByIdAsync(input, headers);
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

		[HttpGet]
		public async Task<IActionResult> UnitRequest(string msg, string Status)
		{
			#region MenuTab
			ViewBag.UnTabExpand = "is-expanded";
			ViewBag.UnMenuActiveR = "active";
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

			#region GetResidence
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var getResUnitsById = new RpcUnit.RpcUnitClient(channel);
					var input = new ResidentUnitListLookupModel { ResidentId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var units = await getResUnitsById.GetResidentUnitListByIdAsync(input, headers);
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

		#region DeleteById
		[HttpGet]
		public async Task<IActionResult> DeleteUnit(Guid uId, Guid bId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcUnit.RpcUnitClient(channel);
					var input = new UnitLookupModel { UnitId = uId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteUnitAsync(input, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("ViewUnit", new { msg = "Delete", Status = Status, bId = bId });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("ViewUnit", new { msg = "Invalid", Status = Status, bId = bId });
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

				return RedirectToAction("ViewUnit", "Facility", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error.", bId = bId });
			}

		}
		#endregion

		#region DeleteAllUnits
		[HttpPost]
		public async Task<IActionResult> DeleteAllUnit(Guid bId, Guid rId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcUnit.RpcUnitClient(channel);
					var input = new UnitListLookupModel { BuildingId = bId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteAllUnitAsync(input, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("ViewBuilding", new { msg = "Delete", Status = Status, rId = rId });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("ViewBuilding", new { msg = "Invalid", Status = Status, rId = rId });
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

				return RedirectToAction("ViewBuilding", "Facility", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error.", rId = rId });
			}

		}
		#endregion
	}
}
