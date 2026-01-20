using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using Status = RMS.Utility.Models.Status;


namespace RMS.Web.Controllers
{
	public class ComplaintController : Controller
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
			ComplaintVM complaintVM = new ComplaintVM();

			#region MenuTab
			ViewBag.CTabExpand = "is-expanded";
			ViewBag.CMenuActiveA = "active";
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
						var findComplaintById = new RpcComplaint.RpcComplaintClient(channel);
						var input = new ComplaintLookupModel { ComplaintId = cId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var Complaint = await findComplaintById.GetComplaintByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (Complaint.Error == null)
						{
							complaintVM.ComplaintId = Guid.Parse(Complaint.ComplaintId);
							complaintVM.Subject = Complaint.Subject;
							complaintVM.Message = Complaint.Message;
							complaintVM.Status = (Status)Complaint.Status;
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = Complaint.Error.Message });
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

			return View(complaintVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(ComplaintVM ComplaintVM)
		{
			#region MenuTab
			ViewBag.CTabExpand = "is-expanded";
			ViewBag.CMenuActiveA = "active";
			#endregion

			var userId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (ComplaintVM.ComplaintId == Guid.Empty)
				{

					ComplaintRequest complaintRequest = new ComplaintRequest()
					{
						Subject = ComplaintVM.Subject,
						Message = ComplaintVM.Message,
						Status = (StatusModel)ComplaintVM.Status,
						ResidenceId = residenceId?.ToString(),
						UserId = userId?.ToString(),
					};

					// Add Documents
					if (ComplaintVM.ComplaintDocs != null)
					{
						foreach (var item in ComplaintVM.ComplaintDocs)
						{
							ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								complaintDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							complaintRequest.ComplaintDocs.Add(complaintDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addComplaint = new RpcComplaint.RpcComplaintClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addComplaint.InsertComplaintAsync(complaintRequest, headers);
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

					ComplaintRequest complaintRequest = new ComplaintRequest()
					{
						ComplaintId = ComplaintVM.ComplaintId.ToString(),
						Subject = ComplaintVM.Subject,
						Message = ComplaintVM.Message,
						Status = (StatusModel)ComplaintVM.Status
					};

					// Add Documents
					if (ComplaintVM.ComplaintDocs != null)
					{
						foreach (var item in ComplaintVM.ComplaintDocs)
						{
							ComplaintDocsModel complaintDoc = new ComplaintDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								complaintDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							complaintRequest.ComplaintDocs.Add(complaintDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var updateComplaint = new RpcComplaint.RpcComplaintClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await updateComplaint.UpdateComplaintAsync(complaintRequest, headers);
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

				return RedirectToAction("Add", "Complaint", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllComplaint
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status, DateTime FromDate, DateTime ToDate, Guid Building, Guid Unit, Status ListStatus, bool byFilter)
		{
			#region MenuTab
			ViewBag.CTabExpand = "is-expanded";
			ViewBag.CMenuActiveL = "active";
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
				ComplaintVM complaintVM = new ComplaintVM();
				if (FromDate.Year == 0001)
				{
					complaintVM.FromDate = DateTime.Now;

				}
				if (ToDate.Year == 0001)
				{
					complaintVM.ToDate = DateTime.Now;

				}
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

				complaintVM.Building = Building;
				complaintVM.Unit = Unit;
				complaintVM.ListStatus = ListStatus;
				ViewBag.ComplaintList = new ComplaintsList();
                if (byFilter)
                {
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allComplaint = new RpcComplaint.RpcComplaintClient(channel);						 
						var data = new ComplaintRequest();
						data.DateCreated = FromDate.ToString();
						data.DateModified = ToDate.ToString();
						data.ResidenceId = residenceId?.ToString();						 
						data.Status = (StatusModel)ListStatus;
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var ComplaintList = await allComplaint.GetFiltterAllComplaintsAsync(data, headers);
						await channel.ShutdownAsync();
						ViewBag.ComplaintList = ComplaintList;
					}
				}
                
					return View(complaintVM);
			}
			catch (RpcException ex)
			{
				if (ex.Status.StatusCode == Grpc.Core.StatusCode.PermissionDenied)
					return RedirectToAction("PermissionDenied", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unknown)
					return RedirectToAction("Unknown", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				if (ex.Status.StatusCode == Grpc.Core.StatusCode.Unauthenticated)
					return RedirectToAction("Unauthenticated", "Error", new { msg = "Error", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" });

				return RedirectToAction("List", "Complaint", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
						unitVM.UnitId = Guid.Parse(item.UnitId);
						unitVM.UnitPrefix = item.UnitPrefix + '-' + item.UnitFloorNumber + '-' + item.UnitNumber;

						unitVMList.Add(unitVM);
					}
				}

				return Json(unitVMList);
			}

		}


		#region GetDocumentById
		[HttpGet]
		public async Task<IActionResult> GetDocumentById(Guid id)
		{
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findDocById = new RpcComplaint.RpcComplaintClient(channel);
					var input = new ComplaintDocLookupModel { ComplaintDocId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var ComplaintDoc = await findDocById.GetComplaintDocByIdAsync(input, headers);
					await channel.ShutdownAsync();

					if (ComplaintDoc.Error == null)
						return File(ComplaintDoc.File.ToByteArray(), "image/png", "Proof.png");
					else
						return RedirectToAction("List", "Complaint", new { msg = "Invalid", Status = ComplaintDoc?.Error?.Message });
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

				return RedirectToAction("List", "Complaint", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region DeleteComplaint
		[HttpGet]
		public async Task<IActionResult> DeleteComplaint(Guid cId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcComplaint.RpcComplaintClient(channel);
					var input = new ComplaintLookupModel { ComplaintId = cId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteComplaintAsync(input, headers);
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

				return RedirectToAction("List", "Complaint", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
	}
}
