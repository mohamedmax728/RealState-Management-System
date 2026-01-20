using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RMS.Utility.Models;
using RMS.Web.Utility;

namespace RMS.Web.Controllers
{
	public class VisitorController : Controller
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

		#region GetAllVisitor
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status, DateTime FromDate, DateTime ToDate, Guid Building, Guid Unit, string ListStatus, bool byFilter)
		{
			#region MenuTab
			ViewBag.VTabExpand = "is-expanded";
			ViewBag.VMenuActiveL = "active";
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
				VisitorVM visitorVM = new VisitorVM();

				if (FromDate.Year == 0001)
				{
					visitorVM.FromDate = DateTime.Now;

				}
				if (ToDate.Year == 0001)
				{
					visitorVM.ToDate = DateTime.Now;

				}

				visitorVM.Building = Building;
				visitorVM.Unit = Unit;
				visitorVM.ListStatus =ListStatus;
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allVisitor = new RpcResidence.RpcResidenceClient(channel);
					var input = new ResidenceLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var visitorList = await allVisitor.GetResidenceByIdAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.UnitList = visitorList;
					 
				}
				ViewBag.VisitorList = new VisitorsList();
                if (byFilter)
                {
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allVisitor = new RpcVisitor.RpcVisitorClient(channel);					 
						var data = new VisitorRequest();
						data.DateCreated = FromDate.ToString();
						data.DateModified = ToDate.ToString();
						data.ResidenceId = residenceId?.ToString();
						data.BuildingId = Building.ToString();
						data.UnitId = Unit.ToString();
						data.Status = ListStatus == null ? "0": ListStatus;
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var visitorList = await allVisitor.FilterGetAllVisitorsAsync(data, headers);
						await channel.ShutdownAsync();
						ViewBag.VisitorList = visitorList;
					}
				}
               
					return View(visitorVM);
			}
			catch (RpcException ex)
			{
				if (ex.Status.StatusCode == Grpc.Core.StatusCode.PermissionDenied)
					return RedirectToAction("PermissionDenied", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unknown)
					return RedirectToAction("Unknown", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unauthenticated)
					return RedirectToAction("Unauthenticated", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				return RedirectToAction("List", "Visitor", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		[HttpPost]
		public async Task<JsonResult> AjaxMethod(string buildingId)
		{
			using (GrpcChannel channel = httpConnect.Initial())
			{
				var allVisitor = new RpcUnit.RpcUnitClient(channel);
				var input = new UnitListLookupModel { BuildingId = buildingId };
				var headers = new Metadata();
				headers.Add("Authorization", $"Bearer {GetSessionData()}");
				var visitorList = await allVisitor.GetSoldUnitListByIdAsync(input, headers);
				await channel.ShutdownAsync();
				var VisitorList = visitorList.Items;

				List<UnitVM> unitVMList = new List<UnitVM>();

                if (VisitorList != null)
                {
                    foreach (var item in VisitorList)
                    {
						UnitVM unitVM = new UnitVM();
						unitVM.UnitId =Guid.Parse(item.UnitId);
						unitVM.UnitPrefix = item.UnitPrefix+'-'+item.UnitFloorNumber+'-'+item.UnitNumber;

						unitVMList.Add(unitVM);
					}
                }

                return Json(unitVMList);
			}

		}

		#region DeleteVisitor
		[HttpGet]
		public async Task<IActionResult> DeleteVisitor(Guid vId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcVisitor.RpcVisitorClient(channel);
					var input = new VisitorLookupModel { VisitorId = vId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteVisitorAsync(input, headers);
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

				return RedirectToAction("List", "Visitor", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion

	}
}
