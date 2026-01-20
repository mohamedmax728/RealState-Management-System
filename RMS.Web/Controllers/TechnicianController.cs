using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using RMS.Web.Utility;
using System.Security.Cryptography;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
	public class TechnicianController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status, Guid tId)
		{
			TechnicianVM technicianVM = new TechnicianVM();

			#region MenuTab
			ViewBag.TTabExpand = "is-expanded";
			ViewBag.TMenuActiveA = "active";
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
					var allUsers = new RpcUser.RpcUserClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var usersList = await allUsers.GetAllUsersAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.usersList = usersList;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.userLists = ex.Status.StatusCode;
			}
			#endregion

			if (tId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findTechnicianById = new RpcTechnician.RpcTechnicianClient(channel);
						var input = new TechnicianLookupModel { TechnicianId = tId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var technician = await findTechnicianById.GetTechnicianByIdAsync(input, headers);
						await channel.ShutdownAsync();



						if (technician.Error == null)
						{
							technicianVM.TechnicianId = Guid.Parse(technician.TechnicianId);
							technicianVM.TechnicianName = technician.TechnicianName;
							technicianVM.JobTitle = technician.JobTitle;
							technicianVM.Description = technician.Description;
							technicianVM.TechStatus = (Status)technician.Status;
							technicianVM.Priorities = (Priorities)technician.Priorities;
							ViewBag.Docs = technician.TechnicianDocs;


						}
						else
						{
							return RedirectToAction("List", "Technician", new { msg = "Invalid", Status = technician.Error.Message });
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

			return View(technicianVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(TechnicianVM technicianVM)
		{
			#region MenuTab
			ViewBag.TTabExpand = "is-expanded";
			ViewBag.TMenuActiveA = "active";
			#endregion

			var loggedInUserId = HttpContext.Session.GetObject(Session.Id);

			try
			{
				if (technicianVM.TechnicianId == Guid.Empty)
				{

					TechnicianRequest technicianRequest = new TechnicianRequest()
					{
						TechnicianUserId = technicianVM.TechnicianUserId,
						ManagementId = loggedInUserId?.ToString(),
						JobTitle = technicianVM.JobTitle,
						Description = technicianVM.Description,
						Status = (StatusModel)technicianVM.TechStatus,
						Priorities = (PrioritiesModel)technicianVM.Priorities,
					};
					// Add Documents
					if (technicianVM.TechnicianDocs != null)
					{
						foreach (var item in technicianVM.TechnicianDocs)
						{
							TechnicianDocsModel complaintDoc = new TechnicianDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								complaintDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							technicianRequest.TechnicianDocs.Add(complaintDoc);
						}
					}
					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addTechnician = new RpcTechnician.RpcTechnicianClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addTechnician.InsertTechnicianAsync(technicianRequest, headers);
						await channel.ShutdownAsync();
						if (reply.IsOk)
						{
							Status = reply.Response;
							IsOk = reply.IsOk;
							return RedirectToAction("Add", new { msg = "Success", Status = Status   });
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

					TechnicianRequest technicianRequest = new TechnicianRequest()
					{
						TechnicianId = technicianVM.TechnicianId.ToString(),
						TechnicianUserId = technicianVM.TechnicianUserId,
						ManagementId = loggedInUserId?.ToString(),
						JobTitle = technicianVM.JobTitle,
						Description = technicianVM.Description,
						Status = (StatusModel)technicianVM.TechStatus
					};
					// Add Documents
					if (technicianVM.TechnicianDocs != null)
					{
						foreach (var item in technicianVM.TechnicianDocs)
						{
							TechnicianDocsModel complaintDoc = new TechnicianDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								complaintDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							technicianRequest.TechnicianDocs.Add(complaintDoc);
						}
					}
					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addTechnician = new RpcTechnician.RpcTechnicianClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addTechnician.UpdateTechnicianAsync(technicianRequest, headers);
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

				return RedirectToAction("Add", "Technician", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllTechnician
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status , DateTime FromDate, DateTime ToDate, Guid TechnicianUserId, Priorities Priorities, Status TechStatus , bool byFilter)
		{
			#region MenuTab
			ViewBag.TTabExpand = "is-expanded";
			ViewBag.TMenuActiveL = "active";
			TechnicianVM technicianVM = new TechnicianVM();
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
				#region GetUserList
					
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allUsers = new RpcUser.RpcUserClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var empty = new Empty();
						var usersList = await allUsers.GetAllUsersAsync(empty, headers);
						await channel.ShutdownAsync();
						ViewBag.usersList = usersList;

                        if (FromDate.Year ==0001)
                        {
							technicianVM.FromDate = DateTime.Now;

						}
						if (ToDate.Year == 0001)
						{
							technicianVM.ToDate = DateTime.Now;

						}
						technicianVM.Priorities = Priorities;
						technicianVM.TechStatus = TechStatus;
						technicianVM.TechnicianUserId = TechnicianUserId.ToString();

					}

				}
				catch (RpcException ex)
				{
					ViewBag.userLists = ex.Status.StatusCode;
				}
				#endregion
				if (byFilter)
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allTechnician = new RpcTechnician.RpcTechnicianClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var data = new TechnicianRequest();
						data.TechnicianUserId = TechnicianUserId.ToString();
						data.Status = (StatusModel)TechStatus;
						data.Priorities = (PrioritiesModel)Priorities;
						data.DateCreated = FromDate.ToString();
						data.DateModified = ToDate.ToString();
						var technicianList = await allTechnician.GetAllTechniciansFilterAsync(data, headers);
						await channel.ShutdownAsync();
						ViewBag.techniciansList = technicianList;
						return View(technicianVM);
					}
				}
				else
				{
					//using (GrpcChannel channel = httpConnect.Initial())
					//{
					//	var allTechnician = new RpcTechnician.RpcTechnicianClient(channel);
					//	var headers = new Metadata();
					//	headers.Add("Authorization", $"Bearer {GetSessionData()}");
					//	var empty = new Empty();
					//	var technicianList = await allTechnician.GetAllTechniciansAsync(empty, headers);
					//	await channel.ShutdownAsync();
					//}
						ViewBag.techniciansList = new TechniciansList();
						return View(technicianVM);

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

		#region GetDocumentById
		[HttpGet]
		public async Task<IActionResult> GetDocumentById(Guid id)
		{
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findResidenceDocById = new RpcTechnician.RpcTechnicianClient(channel);
					var input = new TechnicianLookupModel { TechnicianId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					TechnicianRequest residenceDoc = await findResidenceDocById.GetTechnicianByIdAsync(input, headers);
					await channel.ShutdownAsync();

					if (residenceDoc.Error == null)
						return File(residenceDoc.Proof.ToByteArray(), "image/png", "Proof.png");
					else
						return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = residenceDoc?.Error?.Message });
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

		#region ViewDocument
		public async Task<IActionResult> ViewDocument(string id)
		{
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var findResidenceDocById = new RpcTechnician.RpcTechnicianClient(channel);
					var input = new TechnicianLookupModel { TechnicianId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					TechnicianDocsModel residenceDoc = await findResidenceDocById.ViewTechnicianByIdAsync(input, headers);
					await channel.ShutdownAsync();

					if (residenceDoc.Error == null)
						return File(residenceDoc.File.ToByteArray(), residenceDoc.FileType, residenceDoc.FileName);
					else
						return RedirectToAction("List", "Technician", new { msg = "Invalid", Status = residenceDoc?.Error?.Message });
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

		#region DeleteTechnician
		[HttpGet]
		public async Task<IActionResult> DeleteTechnician(Guid tId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcTechnician.RpcTechnicianClient(channel);
					var input = new TechnicianLookupModel { TechnicianId = tId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteTechnicianAsync(input, headers);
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

		#region DeleteTechnicianDocument
		[HttpGet]
		public async Task<IActionResult> DeleteTechnicianDocument(Guid tdId , Guid tId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcTechnician.RpcTechnicianClient(channel);
					var input = new TechnicianLookupModel { TechnicianId = tdId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteTechnicianDocumentAsync(input, headers);
					await channel.ShutdownAsync();
					if (reply.IsOk)
					{
						Status = reply.Response;
						IsOk = reply.IsOk;
						return RedirectToAction("Add", new { msg = "Delete", Status = Status , tId = tId });
					}
					else
					{
						Status = "(Error :" + reply.Error.Code + ".)" + " " + reply.Error.Message;
						IsOk = reply.IsOk;
						return RedirectToAction("Add", new { msg = "Invalid", Status = Status, tId = tId });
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
	}
}
