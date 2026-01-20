using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
    public class ManagementController : Controller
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
        public async Task<IActionResult> Add(string msg, string Status, Guid mId)
        {
            ManagementVM ManagementVM = new ManagementVM();

            #region MenuTab
            ViewBag.MTabExpand = "is-expanded";
            ViewBag.MMenuActiveA = "active";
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

            if (mId != Guid.Empty)
            {
                try
                {
                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var findManagementById = new RpcManagement.RpcManagementClient(channel);
                        var input = new ManagementLookupModel { ManagementId = mId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var Management = await findManagementById.GetManagementByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (Management.Error == null)
                        {
                            ManagementVM.ManagementId = Guid.Parse(Management.ManagementId);
                            ManagementVM.Name = Management.Name;
                            ManagementVM.PhoneNumber = Management.PhoneNumber;
                            ManagementVM.OfficeNumber = Management.OfficeNumber;
                            ManagementVM.EmailAddress = Management.EmailAddress;
                            ManagementVM.Address1 = Management.Address1;
                            ManagementVM.Address2 = Management.Address2;
                            ManagementVM.City = Management.City;
                            ManagementVM.State = (StateList)Management.State;
                            ManagementVM.ZipCode = Management.ZipCode;
                            ManagementVM.Country = Management.Country;
                            ManagementVM.Description = Management.Description;
                            ManagementVM.Status = (Status)Management.Status;
                        }
                        else
                        {
                            return RedirectToAction("List", "Management", new { msg = "Invalid", Status = Management.Error.Message });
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

            return View(ManagementVM);
        }

        [HttpPost]
        public async Task<IActionResult> Add(ManagementVM managementVM)
        {
            #region MenuTab
            ViewBag.MTabExpand = "is-expanded";
            ViewBag.MMenuActiveA = "active";
            #endregion

            try
            {
                if (managementVM.ManagementId == Guid.Empty)
                {
                    ManagementRequest managementRequest = new ManagementRequest()
                    {
                        Name = managementVM.Name,
                        PhoneNumber = managementVM.PhoneNumber,
                        OfficeNumber = managementVM.OfficeNumber,
                        EmailAddress = managementVM.EmailAddress,
                        Address1 = managementVM.Address1,
                        Address2 = managementVM.Address2,
                        City = managementVM.City,
                        State = (StateListModel)managementVM.State,
                        ZipCode = managementVM.ZipCode,
                        Country = managementVM.Country,
                        Description = managementVM.Description,
                        Status = (StatusModel)managementVM.Status,
                    };

                    if (managementVM.ManagementDocs != null)
                    {
                        foreach (var item in managementVM.ManagementDocs)
                        {
                            ManagementDocModel managementDocModel = new ManagementDocModel()
                            {
                                FileName = item.FileName,
                                FileType = item.ContentType
                            };

                            using (var stream = new MemoryStream())
                            {
                                await item.CopyToAsync(stream);
                                managementDocModel.File = ByteString.CopyFrom(stream.ToArray());
                            }
                            managementRequest.ManagementDocs.Add(managementDocModel);
                        }
                    }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addManagement = new RpcManagement.RpcManagementClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addManagement.InsertManagementAsync(managementRequest, headers);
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
                    ManagementRequest managementRequest = new ManagementRequest()
                    {
                        ManagementId = managementVM.ManagementId.ToString(),
                        Name = managementVM.Name,
                        PhoneNumber = managementVM.PhoneNumber,
                        OfficeNumber = managementVM.OfficeNumber,
                        EmailAddress = managementVM.EmailAddress,
                        Address1 = managementVM.Address1,
                        Address2 = managementVM.Address2,
                        City = managementVM.City,
                        State = (StateListModel)managementVM.State,
                        ZipCode = managementVM.ZipCode,
                        Country = managementVM.Country,
                        Description = managementVM.Description,
                        Status = (StatusModel)managementVM.Status
                    };

                    if (managementVM.ManagementDocs != null)
                    {
                        foreach (var item in managementVM.ManagementDocs)
                        {
                            ManagementDocModel managementDocModel = new ManagementDocModel()
                            {
                                FileName = item.FileName,
                                FileType = item.ContentType
                            };

                            using (var stream = new MemoryStream())
                            {
                                await item.CopyToAsync(stream);
                                managementDocModel.File = ByteString.CopyFrom(stream.ToArray());
                            }
                            managementRequest.ManagementDocs.Add(managementDocModel);
                        }
                    }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addManagement = new RpcManagement.RpcManagementClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addManagement.UpdateManagementAsync(managementRequest, headers);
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

                return RedirectToAction("Add", "Management", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region GetAllManagement
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.MTabExpand = "is-expanded";
            ViewBag.MMenuActiveL = "active";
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
                    var allManagement = new RpcManagement.RpcManagementClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var ManagementList = await allManagement.GetAllManagementsAsync(empty, headers);
                    await channel.ShutdownAsync();
                    ViewBag.ManagementLists = ManagementList;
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

                return RedirectToAction("List", "Management", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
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
                    var findManagementDocById = new RpcManagement.RpcManagementClient(channel);
                    var input = new ManagementDocLookUpModel { ManagementDocId = id.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var ManagementDoc = await findManagementDocById.GetManagementDocByIdAsync(input, headers);
                    await channel.ShutdownAsync();

                    if (ManagementDoc.Error == null)
                        return File(ManagementDoc.File.ToByteArray(), ManagementDoc.FileType, ManagementDoc.FileName);
                    else
                        return RedirectToAction("List", "Management", new { msg = "Invalid", Status = ManagementDoc?.Error?.Message });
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

                return RedirectToAction("List", "Management", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region DeleteManagement
        [HttpGet]
        public async Task<IActionResult> DeleteManagement(Guid mId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcManagement.RpcManagementClient(channel);
                    var input = new ManagementLookupModel { ManagementId = mId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteManagementAsync(input, headers);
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

                return RedirectToAction("List", "Management", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion
    }
}
