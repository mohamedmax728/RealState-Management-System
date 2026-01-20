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

namespace RMS.Web.Controllers
{
    public class ResidenceController : Controller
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

        #region Insert & Update
        [HttpGet]
        public async Task<IActionResult> Add(string msg, string Status, Guid resId)
        {
            ResidenceVM residenceVM = new ResidenceVM();

            #region MenuTab
            ViewBag.RTabExpand = "is-expanded";
            ViewBag.RMenuActiveA = "active";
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

            #region GetFacilityList
            try
            {
                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var allFacility = new RpcFacility.RpcFacilityClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var facilitiesList = await allFacility.GetAllFacilitiesAsync(empty, headers);
                    await channel.ShutdownAsync();
                    ViewBag.facilityLists = facilitiesList;
                }
            }
            catch (RpcException ex)
            {
                ViewBag.facilityLists = ex.Status.StatusCode;
            }
            #endregion

            #region GetBuildingList
            try
            {
                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var allBuilding = new RpcBuilding.RpcBuildingClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var buildingList = await allBuilding.GetAllBuildingsAsync(empty, headers);
                    await channel.ShutdownAsync();
                    //var filterBuilding = buildingList.Items.Where(x => x.Status == StatusModel.Active && x.Residence == null).ToList();
                    ViewBag.BuildingLists = buildingList;
                }
            }
            catch (RpcException ex)
            {
                ViewBag.BuildingLists = ex.Status.StatusCode;
            }
            #endregion

            #region GetManagementList
            try
            {
                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var allManagement = new RpcManagement.RpcManagementClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var ManagementList = await allManagement.GetAllManagementsAsync(empty, headers);
                    await channel.ShutdownAsync();
                    ViewBag.ManagementLists = ManagementList;
                }
            }
            catch (RpcException ex)
            {
                ViewBag.ManagementLists = ex.Status.StatusCode;
            }
            #endregion

            if (resId != Guid.Empty)
            {
                try
                {
                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var findResidenceById = new RpcResidence.RpcResidenceClient(channel);
                        var input = new ResidenceLookupModel { ResidenceId = resId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var residence = await findResidenceById.GetResidenceByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (residence.Error == null)
                        {
                            residenceVM.ResidenceId = Guid.Parse(residence.ResidenceId);
                            residenceVM.ResidenceName = residence.ResidenceName;
                            residenceVM.ResidenceType = (ResidenceType)residence.ResidenceType;
                            residenceVM.PhoneNumber = residence.PhoneNumber;
                            residenceVM.OfficeNumber = residence.OfficeNumber;
                            residenceVM.EmailAddress = residence.EmailAddress;
                            residenceVM.Address1 = residence.Address1;
                            residenceVM.Address2 = residence.Address2;
                            residenceVM.City = residence.City;
                            residenceVM.State = (StateList)residence.State;
                            residenceVM.ZipCode = residence.ZipCode;
                            residenceVM.Country = residence.Country;
                            residenceVM.Description = residence.Description;
                            residenceVM.Status = (Status)residence.Status;
                            residenceVM.Price = residence.Price;
                            residenceVM.Management = Guid.Parse(residence.ManagementId);
                            residenceVM.ManagementName = residence.ManagementName;
                            residenceVM.SubscriptionStart = residence.SubscriptionStart;
                            residenceVM.SubscriptionEnd = residence.SubscriptionEnd;

                            List<ResFacilityVM> resFacilityVMs = new List<ResFacilityVM>();
                            List<ResBuildingVM> resBuildingVMs = new List<ResBuildingVM>();

                            if (residence.ResFacility != null)
                            {
                                foreach (var item in residence.ResFacility)
                                {
                                    ResFacilityVM resFacilityVM = new ResFacilityVM()
                                    {
                                        FacilityId = Guid.Parse(item.FacilityId),
                                        FacilityName = item.FacilityName
                                    };
                                    resFacilityVMs.Add(resFacilityVM);
                                }
                            }
                            residenceVM.ResFacilityVM = resFacilityVMs;

                            if (residence.ResBuilding != null)
                            {
                                foreach (var item in residence.ResBuilding)
                                {
                                    ResBuildingVM resBuildingVM = new ResBuildingVM()
                                    {
                                        BuildingId = Guid.Parse(item.BuildingId),
                                        BuildingName = item.BuildingName
                                    };
                                    resBuildingVMs.Add(resBuildingVM);
                                }
                            }
                            residenceVM.ResBuildingVM = resBuildingVMs;
                        }
                        else
                        {
                            return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = residence.Error.Message });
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

            return View(residenceVM);
        }

        [HttpPost]
        public async Task<IActionResult> Add(ResidenceVM residenceVM)
        {
            #region MenuTab
            ViewBag.RTabExpand = "is-expanded";
            ViewBag.RMenuActiveA = "active";
            #endregion

            try
            {
                if (residenceVM.ResidenceId == Guid.Empty)
                {
                    ResidenceRequest residenceRequest = new ResidenceRequest()
                    {
                        ResidenceName = residenceVM.ResidenceName,
                        ResidenceType = (ResidenceTypeModel)residenceVM.ResidenceType,
                        PhoneNumber = residenceVM.PhoneNumber,
                        OfficeNumber = residenceVM.OfficeNumber,
                        EmailAddress = residenceVM.EmailAddress,
                        Address1 = residenceVM.Address1,
                        Address2 = residenceVM.Address2,
                        City = residenceVM.City,
                        State = (StateListModel)residenceVM.State,
                        ZipCode = residenceVM.ZipCode,
                        Country = residenceVM.Country,
                        Description = residenceVM.Description,
                        Status = (StatusModel)residenceVM.Status,
                        Price = residenceVM.Price,
                        ManagementId = residenceVM?.Management.ToString(),
                        SubscriptionStart = residenceVM?.SubscriptionStart,
                        SubscriptionEnd = residenceVM?.SubscriptionEnd,
                        VisitorParking = (int)(residenceVM?.Parkingcount!),
                        Residencecount = (int)(residenceVM?.Residencecount!),
                    };

                    // Add Buildings
                    if (residenceVM?.Buildings != null)
                    {
                        List<ResBuilding> resBuildings = new List<ResBuilding>();
                        foreach (var building in residenceVM.Buildings)
                        {
                            ResBuilding resBuilding = new ResBuilding()
                            {
                                BuildingId = building.ToString(),
                            };
                            resBuildings.Add(resBuilding);
                        }
                        residenceRequest.ResBuilding.Add(resBuildings);
                    }

                    // Add Facilities
                    if (residenceVM?.Facilities != null)
                    {
                        List<ResFacility> resFacilities = new List<ResFacility>();

                        foreach (var facility in residenceVM.Facilities)
                        {
                            ResFacility resFacility = new ResFacility()
                            {
                                FacilityId = facility.ToString(),
                            };
                            resFacilities.Add(resFacility);
                        }

                        residenceRequest.ResFacility.Add(resFacilities);
                    }

                    // Add Documents
                    if (residenceVM?.ResidenceDocs != null)
                    {
                        foreach (var item in residenceVM.ResidenceDocs)
                        {
                            ResidenceDocModel residenceDocModel = new ResidenceDocModel()
                            {
                                FileName = item.FileName,
                                FileType = item.ContentType
                            };

                            using (var stream = new MemoryStream())
                            {
                                await item.CopyToAsync(stream);
                                residenceDocModel.File = ByteString.CopyFrom(stream.ToArray());
                            }
                            residenceRequest.ResidenceDocs.Add(residenceDocModel);
                        }
                    }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addResidence = new RpcResidence.RpcResidenceClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addResidence.InsertResidenceAsync(residenceRequest, headers);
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
                    ResidenceRequest residenceRequest = new ResidenceRequest()
                    {
                        ResidenceId = residenceVM.ResidenceId.ToString(),
                        ResidenceName = residenceVM.ResidenceName,
                        ResidenceType = (ResidenceTypeModel)residenceVM.ResidenceType,
                        PhoneNumber = residenceVM.PhoneNumber,
                        OfficeNumber = residenceVM.OfficeNumber,
                        EmailAddress = residenceVM.EmailAddress,
                        Address1 = residenceVM.Address1,
                        Address2 = residenceVM.Address2,
                        City = residenceVM.City,
                        State = (StateListModel)residenceVM.State,
                        ZipCode = residenceVM.ZipCode,
                        Country = residenceVM.Country,
                        Description = residenceVM.Description,
                        Status = (StatusModel)residenceVM.Status,
                        Price = residenceVM.Price,
                        ManagementId = residenceVM?.Management.ToString(),
						SubscriptionStart = residenceVM?.SubscriptionStart,
						SubscriptionEnd = residenceVM?.SubscriptionEnd,
					};

                    // Add Buildings
                    if (residenceVM?.Buildings != null)
                    {
                        List<ResBuilding> resBuildings = new List<ResBuilding>();
                        foreach (var building in residenceVM.Buildings)
                        {
                            ResBuilding resBuilding = new ResBuilding()
                            {
                                BuildingId = building.ToString(),
                            };
                            resBuildings.Add(resBuilding);
                        }
                        residenceRequest.ResBuilding.Add(resBuildings);
                    }

                    // Add Facilities
                    if (residenceVM?.Facilities != null)
                    {
                        List<ResFacility> resFacilities = new List<ResFacility>();

                        foreach (var facility in residenceVM.Facilities)
                        {
                            ResFacility resFacility = new ResFacility()
                            {
                                FacilityId = facility.ToString(),
                            };
                            resFacilities.Add(resFacility);
                        }

                        residenceRequest.ResFacility.Add(resFacilities);
                    }

                    // Add Documents
                    if (residenceVM?.ResidenceDocs != null)
                    {
                        foreach (var item in residenceVM.ResidenceDocs)
                        {
                            ResidenceDocModel residenceDocModel = new ResidenceDocModel()
                            {
                                FileName = item.FileName,
                                FileType = item.ContentType
                            };

                            using (var stream = new MemoryStream())
                            {
                                await item.CopyToAsync(stream);
                                residenceDocModel.File = ByteString.CopyFrom(stream.ToArray());
                            }
                            residenceRequest.ResidenceDocs.Add(residenceDocModel);
                        }
                    }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addResidence = new RpcResidence.RpcResidenceClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addResidence.UpdateResidenceAsync(residenceRequest, headers);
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

                return RedirectToAction("Add", "Residence", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region GetAllResidence
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.RTabExpand = "is-expanded";
            ViewBag.RMenuActiveL = "active";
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

					var allResidence = new RpcResidence.RpcResidenceClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var residenceList = await allResidence.GetAllResidencesAsync(empty, headers);
                    await channel.ShutdownAsync();
                    ViewBag.residenceLists = residenceList;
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

                return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
                    var findResidenceDocById = new RpcResidence.RpcResidenceClient(channel);
                    var input = new ResidenceDocLookUpModel { ResidenceDocId = id.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var residenceDoc = await findResidenceDocById.GetResidenceDocByIdAsync(input, headers);
                    await channel.ShutdownAsync();

                    if (residenceDoc.Error == null)
                        return File(residenceDoc.File.ToByteArray(), residenceDoc.FileType, residenceDoc.FileName);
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

                return RedirectToAction("List", "Residence", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
        public async  Task<IActionResult> GetQrcodeById(Guid id)
        {
            #region MenuTab
            ViewBag.RTabExpand = "is-expanded";
            ViewBag.RMenuActiveL = "active";
            #endregion
            try
            {
                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var allResidence = new RpcResidence.RpcResidenceClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var ResidenceLookupModel = new ResidenceLookupModel();
                    ResidenceLookupModel.ResidenceId = id.ToString();
                    var residenceInfo = await allResidence.GetResidenceByIdAsync(ResidenceLookupModel, headers);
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

        #region DeleteResidence
        [HttpGet]
        public async Task<IActionResult> DeleteResidence(Guid resId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcResidence.RpcResidenceClient(channel);
                    var input = new ResidenceLookupModel { ResidenceId = resId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteResidenceAsync(input, headers);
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


		#region GetAllVisitor
		[HttpGet]
		public async Task<IActionResult> ParkingList(string msg, string Status)
		{
			#region MenuTab
			ViewBag.RTabExpand = "is-expanded";
			ViewBag.VMenuActivePL = "active";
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
					var allVisitor = new RpcResidence.RpcResidenceClient(channel);
					var input = new ResidenceLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var visitorList = await allVisitor.GetResidenceAllParkingListByIdAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.UnitParkingList = visitorList;

				}
				 

				return View();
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
