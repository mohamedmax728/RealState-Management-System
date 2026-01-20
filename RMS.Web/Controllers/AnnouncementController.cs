using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;

namespace RMS.Web.Controllers
{
	public class AnnouncementController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status, Guid aId)
		{
			AnnouncementVM announcementVM = new AnnouncementVM();

			#region MenuTab
			ViewBag.ANTabExpand = "is-expanded";
			ViewBag.ANMenuActiveA = "active";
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

			#region GetUserList
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allUsers = new RpcUser.RpcUserClient(channel);
					var input = new ResidenceUserLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var usersList = await allUsers.GetAllResidentUsersAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.usersList = usersList;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.userLists = ex.Status.StatusCode;
			}
			#endregion

			if (aId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findAnnouncementById = new RpcAnnouncement.RpcAnnouncementClient(channel);
						var input = new AnnouncementLookupModel { AnnouncementId = aId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var announcement = await findAnnouncementById.GetAnnouncementByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (announcement.Error == null)
						{
							announcementVM.AnnouncementId = Guid.Parse(announcement.AnnouncementId);
							announcementVM.Title = announcement.Title;
							announcementVM.Description = announcement.Description;

							 

							if (announcement.UserList.Count != 0)
							{
								List<Guid> users = new List<Guid>();

								foreach (var item in announcement.UserList)
								{
									users.Add(Guid.Parse(item.UserId));
								}

								announcementVM.Users = users;
							}
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = announcement.Error.Message });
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

			return View(announcementVM);
		}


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
		[HttpPost]
		public async Task<IActionResult> Add(AnnouncementVM announcementVM)
		{
			#region MenuTab
			ViewBag.ANTabExpand = "is-expanded";
			ViewBag.ANMenuActiveA = "active";
			#endregion

			var userId = HttpContext.Session.GetObject(Session.Id);
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (announcementVM.AnnouncementId == Guid.Empty)
				{

					AnnouncementRequest announcementRequest = new AnnouncementRequest()
					{
						Title = announcementVM.Title,
						Description = announcementVM.Description,
						AnnouncementType = (AnnouncementTypeModel)announcementVM.AnnouncementType,
						Building = announcementVM.Building.ToString(),
						ResidenceId = residenceId?.ToString(),
						CreatedByUserId = userId?.ToString()
					};
					if (announcementVM.Unit != Guid.Empty)
					{
						announcementRequest.Users = announcementVM.Unit.ToString();
					}
                    else
                    {
						announcementRequest.Users = Guid.Empty.ToString();
					}



                    // Add Documents
                    if (announcementVM?.AnnouncementDocs != null)
					{
						foreach (var item in announcementVM.AnnouncementDocs)
						{
							AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								announcementDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							announcementRequest.AnnouncementDocs.Add(announcementDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addAnnouncement = new RpcAnnouncement.RpcAnnouncementClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addAnnouncement.InsertAnnouncementAsync(announcementRequest, headers);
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

					AnnouncementRequest announcementRequest = new AnnouncementRequest()
					{
						AnnouncementId = announcementVM.AnnouncementId.ToString(),
						Title = announcementVM.Title,
						Description = announcementVM.Description,
						ResidenceId = residenceId?.ToString(),
					};

					

					// Add Documents
					if (announcementVM.AnnouncementDocs != null)
					{
						foreach (var item in announcementVM.AnnouncementDocs)
						{
							AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								announcementDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							announcementRequest.AnnouncementDocs.Add(announcementDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var updateAnnouncement = new RpcAnnouncement.RpcAnnouncementClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await updateAnnouncement.UpdateAnnouncementAsync(announcementRequest, headers);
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

				return RedirectToAction("Add", "Announcement", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllAnnouncement
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status , DateTime FromDate, DateTime ToDate, Guid Building, Guid Unit, string ListStatus, bool byFilter)
		{
			#region MenuTab
			ViewBag.ANTabExpand = "is-expanded";
			ViewBag.ANMenuActiveL = "active";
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
				AnnouncementVM announcementVM = new AnnouncementVM();
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allAnnouncement = new RpcAnnouncement.RpcAnnouncementClient(channel);
					var input = new ResAnnouncementLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var AnnouncementList = await allAnnouncement.GetAllAnnouncementsAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.AnnouncementList = AnnouncementList;
					return View(announcementVM);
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

				return RedirectToAction("List", "Announcement", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetDocumentById
		[HttpGet]
		public async Task<IActionResult> GetDocumentById(Guid id)
		{
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findDocById = new RpcAnnouncement.RpcAnnouncementClient(channel);
					var input = new AnnouncementDocLookupModel { AnnouncementDocId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var AnnouncementDoc = await findDocById.GetAnnouncementDocByIdAsync(input, headers);
					await channel.ShutdownAsync();

					if (AnnouncementDoc.Error == null)
						return File(AnnouncementDoc.File.ToByteArray(), AnnouncementDoc.FileType, AnnouncementDoc.FileName);
					else
						return RedirectToAction("List", "Announcement", new { msg = "Invalid", Status = AnnouncementDoc?.Error?.Message });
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

				return RedirectToAction("List", "Announcement", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region DeleteAnnouncement
		[HttpGet]
		public async Task<IActionResult> DeleteAnnouncement(Guid aId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcAnnouncement.RpcAnnouncementClient(channel);
					var input = new AnnouncementLookupModel { AnnouncementId = aId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteAnnouncementAsync(input, headers);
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

				return RedirectToAction("List", "Announcement", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion

	}
}
