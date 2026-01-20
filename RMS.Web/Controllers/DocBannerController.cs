using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;

namespace RMS.Web.Controllers
{
	public class DocBannerController : Controller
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
		public async Task<IActionResult> Add(string msg, string Status, Guid dbId)
		{
			DocBannerVM docBannerVM = new DocBannerVM();

			#region MenuTab
			ViewBag.DBTabExpand = "is-expanded";
			ViewBag.DBMenuActiveA = "active";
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

			if (dbId != Guid.Empty)
			{
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var findDocBannerById = new RpcDocBanner.RpcDocBannerClient(channel);
						var input = new DocBannerLookupModel { DocBannerId = dbId.ToString() };
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var docBanner = await findDocBannerById.GetDocBannerByIdAsync(input, headers);
						await channel.ShutdownAsync();

						if (docBanner.Error == null)
						{
							docBannerVM.DocBannerId = Guid.Parse(docBanner.DocBannerId);
							docBannerVM.Title = docBanner.Title;
							docBannerVM.Description = docBanner.Description;
							docBannerVM.DocBannerType = (DocBannerType)docBanner.DocBannerType;
						}
						else
						{
							return RedirectToAction("List", "User", new { msg = "Invalid", Status = docBanner.Error.Message });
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

			return View(docBannerVM);
		}

		[HttpPost]
		public async Task<IActionResult> Add(DocBannerVM docBannerVM)
		{
			#region MenuTab
			ViewBag.DBTabExpand = "is-expanded";
			ViewBag.DBMenuActiveA = "active";
			#endregion

			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				if (docBannerVM.DocBannerId == Guid.Empty)
				{

					DocBannerRequest docBannerRequest = new DocBannerRequest()
					{
						Title = docBannerVM.Title,
						Description = docBannerVM.Description,
						DocBannerType = (DocBannerTypeModel)docBannerVM.DocBannerType,
						ResidenceId = residenceId?.ToString(),
					};

					// Add Documents
					if (docBannerVM.DocBannerDocs != null)
					{
						foreach (var item in docBannerVM.DocBannerDocs)
						{
							DocBannerDocsModel docBannerDoc = new DocBannerDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								docBannerDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							docBannerRequest.DocBannerDocs.Add(docBannerDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var addDocBanner = new RpcDocBanner.RpcDocBannerClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await addDocBanner.InsertDocBannerAsync(docBannerRequest, headers);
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

					DocBannerRequest docBannerRequest = new DocBannerRequest()
					{
						DocBannerId = docBannerVM.DocBannerId.ToString(),
						Title = docBannerVM.Title,
						Description = docBannerVM.Description,
						DocBannerType = (DocBannerTypeModel)docBannerVM.DocBannerType
					};

					// Add Documents
					if (docBannerVM.DocBannerDocs != null)
					{
						foreach (var item in docBannerVM.DocBannerDocs)
						{
							DocBannerDocsModel docBannerDoc = new DocBannerDocsModel()
							{
								FileName = item.FileName,
								FileType = item.ContentType
							};

							using (var stream = new MemoryStream())
							{
								await item.CopyToAsync(stream);
								docBannerDoc.File = ByteString.CopyFrom(stream.ToArray());
							}
							docBannerRequest.DocBannerDocs.Add(docBannerDoc);
						}
					}

					string? Status;
					bool IsOk;

					using (GrpcChannel channel = httpConnect.Initial())
					{
						var updateDocBanner = new RpcDocBanner.RpcDocBannerClient(channel);
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var reply = await updateDocBanner.UpdateDocBannerAsync(docBannerRequest, headers);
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

				return RedirectToAction("Add", "DocBanner", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region GetAllDocBanner
		[HttpGet]
		public async Task<IActionResult> List(string msg, string Status)
		{
			#region MenuTab
			ViewBag.DBTabExpand = "is-expanded";
			ViewBag.DBMenuActiveL = "active";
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
					var allDocBanner = new RpcDocBanner.RpcDocBannerClient(channel);
					var input = new ResDocBannerLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var docBannerList = await allDocBanner.GetAllDocBannersAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.docBannerList = docBannerList;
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

				return RedirectToAction("List", "DocBanner", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
					var findDocById = new RpcDocBanner.RpcDocBannerClient(channel);
					var input = new DocBannerDocLookupModel { DocBannerDocId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var docBannerDoc = await findDocById.GetDocBannerDocByIdAsync(input, headers);
					await channel.ShutdownAsync();

					if (docBannerDoc.Error == null)
						return File(docBannerDoc.File.ToByteArray(), docBannerDoc.FileType, docBannerDoc.FileName);
					else
						return RedirectToAction("List", "DocBanner", new { msg = "Invalid", Status = docBannerDoc?.Error?.Message });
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

				return RedirectToAction("List", "DocBanner", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion

		#region DeleteDocBanner
		[HttpGet]
		public async Task<IActionResult> DeleteDocBanner(Guid dbId)
		{
			try
			{
				string? Status;
				bool IsOk;

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var DeleteById = new RpcDocBanner.RpcDocBannerClient(channel);
					var input = new DocBannerLookupModel { DocBannerId = dbId.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await DeleteById.DeleteDocBannerAsync(input, headers);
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

				return RedirectToAction("List", "DocBanner", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}

		}
		#endregion
	}
}
