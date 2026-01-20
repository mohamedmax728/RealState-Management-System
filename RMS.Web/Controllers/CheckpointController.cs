using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using QRCoder;
using RMS.Utility.Models;
using RMS.Web.Utility;
using System.Drawing.Imaging;
using System.Drawing;
using Status = RMS.Utility.Models.Status;
using RMS.Utility.Models.Enum;

namespace RMS.Web.Controllers
{
    public class CheckpointController : Controller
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
            CheckpointVM Checkpoint = new CheckpointVM();

            #region MenuTab
            ViewBag.CVTabExpand = "is-expanded";
            ViewBag.CVMenuActiveA = "active";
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
                        var findCheckpointById = new RpcCheckpoint.RpcCheckpointClient(channel);
                        var input = new CheckpointLookupModel { CheckpointId = cId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var CheckpointRequest = await findCheckpointById.GetCheckpointByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (CheckpointRequest.Error == null)
                        {
                            Checkpoint.CheckpointId = Guid.Parse(CheckpointRequest.CheckpointId);
                            Checkpoint.Title = CheckpointRequest.Title;
                            Checkpoint.Description = CheckpointRequest.Description;
                            Checkpoint.Status = (Status)CheckpointRequest.Status;
                        }
                        else
                        {
                            return RedirectToAction("List", "User", new { msg = "Invalid", Status = CheckpointRequest.Error.Message });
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

                    return RedirectToAction("List", "Checkpoint", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
                }

            }

            return View(Checkpoint);
        }

        [HttpPost]
        public async Task<IActionResult> Add(CheckpointVM CheckpointVM)
        {
            #region MenuTab
            ViewBag.CVTabExpand = "is-expanded";
            ViewBag.CVMenuActiveA = "active";
			#endregion

			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
            {
                if (CheckpointVM.CheckpointId == Guid.Empty)
                {
                    CheckpointRequest CheckpointRequest = new CheckpointRequest()
                    {
                        Title = CheckpointVM.Title,
                        Description = CheckpointVM.Description,
                        CheckpointCont = CheckpointVM.NumberOfCheckpoint.ToString(),
                        Status = (StatusModel)CheckpointVM.Status,
						ResidenceId = residenceId?.ToString()
					};

                     

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addCheckpoint = new RpcCheckpoint.RpcCheckpointClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addCheckpoint.InsertCheckpointAsync(CheckpointRequest, headers);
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

                    CheckpointRequest CheckpointRequest = new CheckpointRequest()
                    {
                        CheckpointId = CheckpointVM.CheckpointId.ToString(),
                        Title = CheckpointVM.Title,
						Description = CheckpointVM.Description,
                        Status = (StatusModel)CheckpointVM.Status,
                    };

                    if (CheckpointVM.File != null)
                        using (var stream = new MemoryStream())
                        {
                            await CheckpointVM.File.CopyToAsync(stream);
                            CheckpointRequest.File = ByteString.CopyFrom(stream.ToArray());
                        }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var updateCheckpoint = new RpcCheckpoint.RpcCheckpointClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await updateCheckpoint.UpdateCheckpointAsync(CheckpointRequest, headers);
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

                return RedirectToAction("Add", "ServiceProvider", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region GetAllCheckpoint
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.CVTabExpand = "is-expanded";
            ViewBag.CVMenuActiveL = "active";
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
                    var allCheckpoints = new RpcCheckpoint.RpcCheckpointClient(channel);
                    var input = new ResCheckpointLookupModel { ResidenceId = residenceId?.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var checkpointList = await allCheckpoints.GetAllCheckpointsAsync(input, headers);
                    await channel.ShutdownAsync();
                    ViewBag.CheckpointLists = checkpointList;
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

                return RedirectToAction("List", "ServiceProvider", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
		#endregion

		#region GetAllCheckpoint
		[HttpGet]
		public async Task<IActionResult> CheckList(string msg, string Status, DateTime FromDate, DateTime ToDate, Guid GuardUserId, Guid CheckpointId, bool byFilter)
		{
			#region MenuTab
			ViewBag.CVvTabExpand = "is-expanded";
			ViewBag.CVvMenuActiveL = "active";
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

			CheckpointVM checkpointVM = new CheckpointVM();

			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
			{
				//AllCheckpoints

				using (GrpcChannel channel = httpConnect.Initial())
                {
                    var allCheckpoints = new RpcCheckpoint.RpcCheckpointClient(channel);
                    var input = new ResCheckpointLookupModel { ResidenceId = residenceId?.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var checkpointList = await allCheckpoints.GetAllCheckpointsAsync(input, headers);
                    await channel.ShutdownAsync();
                    ViewBag.Checkpoints = checkpointList;
                   
                }
				//AllUsers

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
				 

				if (FromDate.Year == 0001)
				{
					checkpointVM.FromDate = DateTime.Now;

				}
				if (ToDate.Year == 0001)
				{
					checkpointVM.ToDate = DateTime.Now;

				}
				checkpointVM.GuardUserId = GuardUserId;
				checkpointVM.CheckpointId = CheckpointId;

				if (byFilter)
                {
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var allCheckpoints = new RpcCheckpoint.RpcCheckpointClient(channel);
                        var input = new CheckpointVisitRequest(); 
                        input.ResidenceId = residenceId?.ToString();
                        input.UserId = GuardUserId.ToString();
						input.CheckpointId = CheckpointId.ToString();
						input.DateCreated = FromDate.ToString();
						input.DateModified = ToDate.ToString();
						var headers = new Metadata();
						headers.Add("Authorization", $"Bearer {GetSessionData()}");
						var empty = new Empty();
						var checkpointList = await allCheckpoints.GetAllVisiteFilterCheckpointsAsync(input, headers);
						await channel.ShutdownAsync();
						ViewBag.CheckpointLists = checkpointList;
						return View(checkpointVM);
					}

				}
                else
                {
                    ViewBag.CheckpointLists = null;
						return View(checkpointVM);
					 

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

				return RedirectToAction("List", "ServiceProvider", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion
		#region GetQrcodeById

		public static string GenerateQRCode(string Code)
		{


			QRCodeGenerator qrGenerator = new QRCodeGenerator();
			QRCodeData qrCodeData = qrGenerator.CreateQrCode(Code, QRCodeGenerator.ECCLevel.Q);
			QRCode qrCode = new QRCode(qrCodeData);

			using (Bitmap bitmap = qrCode.GetGraphic(20))
			{
				using (MemoryStream ms = new MemoryStream())
				{
					bitmap.Save(ms, ImageFormat.Png);
					byte[] byteImage = ms.ToArray();
					string imageBase64 = "data:image/png;base64," + Convert.ToBase64String(byteImage);
					return imageBase64;
				}
			}
		}
		[HttpGet]
		public async Task<IActionResult> GetQrcodeById(Guid id)
		{
			#region MenuTab
			ViewBag.RTabExpand = "is-expanded";
			ViewBag.RMenuActiveL = "active";
			#endregion
			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var allResidence = new RpcCheckpoint.RpcCheckpointClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var ResidenceLookupModel = new CheckpointLookupModel();
					ResidenceLookupModel.CheckpointId = id.ToString();
					var residenceInfo = await allResidence.GetCheckpointByIdAsync(ResidenceLookupModel, headers);
					await channel.ShutdownAsync();
					ViewBag.residenceInfo = residenceInfo;
					ViewBag.residenceQR = GenerateQRCode(id.ToString());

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

				return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
			}
		}
		#endregion
		#region DeleteCheckpoint
		[HttpGet]
        public async Task<IActionResult> DeleteCheckpoint(Guid cId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcCheckpoint.RpcCheckpointClient(channel);
                    var input = new CheckpointLookupModel { CheckpointId = cId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteCheckpointAsync(input, headers);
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

                return RedirectToAction("List", "ServiceProvider", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
					var findResidenceDocById = new RpcCheckpoint.RpcCheckpointClient(channel);
					var input = new CheckpointRequest { CheckpointId = id.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					CheckpointVisitRequest residenceDoc = await findResidenceDocById.GetVisiteCheckpointByIdAsync(input, headers);
					await channel.ShutdownAsync();

                    if (residenceDoc.Error == null)
                    {
						byte[] bytes = residenceDoc.Proof.ToByteArray();
                        var img = System.Convert.ToBase64String(bytes);
						return File("data:image;base64,"+img, "image/jpeg", "Proof");
                    }
                    else
                    {
                        return RedirectToAction("List", "CheckList", new { msg = "Invalid", Status = residenceDoc?.Error?.Message });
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
