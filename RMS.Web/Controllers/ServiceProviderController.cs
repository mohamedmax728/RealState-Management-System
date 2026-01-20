using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
    public class ServiceProviderController : Controller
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
        public async Task<IActionResult> Add(string msg, string Status, Guid sId)
        {
            SerProviderVM serProvider = new SerProviderVM();

            #region MenuTab
            ViewBag.STabExpand = "is-expanded";
            ViewBag.SMenuActiveA = "active";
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

			if (sId != Guid.Empty)
            {
                try
                {
                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var findSerProviderById = new RpcSerProvider.RpcSerProviderClient(channel);
                        var input = new SerProviderLookupModel { SerProviderId = sId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var serProviderRequest = await findSerProviderById.GetSerProviderByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (serProviderRequest.Error == null)
                        {
                            serProvider.SerProviderId = Guid.Parse(serProviderRequest.SerProviderId);
                            serProvider.CompanyName = serProviderRequest.CompanyName;
                            serProvider.Description = serProviderRequest.Description;
                            serProvider.PhoneNumber = serProviderRequest.PhoneNumber;
                            serProvider.Link = serProviderRequest.Link;
                            serProvider.Natureofbusiness = serProviderRequest.Natureofbusiness;
                            serProvider.Price = serProviderRequest.Price;
                            serProvider.Status = (Status)serProviderRequest.Status;
                            if(serProvider.Residence != null)
                            {
								serProvider.Residence = new Residence()
								{
									ResidenceId = serProvider.Residence.ResidenceId,
									ResidenceName = serProvider.Residence.ResidenceName,
								};
							}                            
                        }
                        else
                        {
                            return RedirectToAction("List", "User", new { msg = "Invalid", Status = serProviderRequest.Error.Message });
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

            return View(serProvider);
        }

        [HttpPost]
        public async Task<IActionResult> Add(SerProviderVM serProviderVM)
        {
            #region MenuTab
            ViewBag.STabExpand = "is-expanded";
            ViewBag.SMenuActiveA = "active";
			#endregion

			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			try
            {
                if (serProviderVM.SerProviderId == Guid.Empty)
                {
                    SerProviderRequest serProviderRequest = new SerProviderRequest()
                    {
                        CompanyName = serProviderVM.CompanyName,
                        Description = serProviderVM.Description,
                        PhoneNumber = serProviderVM.PhoneNumber,
                        Link = serProviderVM.Link,
                        Price = serProviderVM.Price,
                        Natureofbusiness = serProviderVM.Natureofbusiness,
                        Status = (StatusModel)serProviderVM.Status,
                        ResidenceId = residenceId?.ToString()
                    };

                    if (serProviderVM.Logo != null)
                        using (var stream = new MemoryStream())
                        {
                            await serProviderVM.Logo.CopyToAsync(stream);
                            serProviderRequest.Logo = ByteString.CopyFrom(stream.ToArray());
                        }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addSerProvider = new RpcSerProvider.RpcSerProviderClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addSerProvider.InsertSerProviderAsync(serProviderRequest, headers);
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

                    SerProviderRequest serProviderRequest = new SerProviderRequest()
                    {
                        SerProviderId = serProviderVM.SerProviderId.ToString(),
                        CompanyName = serProviderVM.CompanyName,
                        Description = serProviderVM.Description,
                        PhoneNumber = serProviderVM.PhoneNumber,
                        Link = serProviderVM.Link,
                        Price = serProviderVM.Price,
                        Natureofbusiness = serProviderVM.Natureofbusiness,
                        Status = (StatusModel)serProviderVM.Status,
                    };

                    if (serProviderVM.Logo != null)
                        using (var stream = new MemoryStream())
                        {
                            await serProviderVM.Logo.CopyToAsync(stream);
                            serProviderRequest.Logo = ByteString.CopyFrom(stream.ToArray());
                        }

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var updateSerProvider = new RpcSerProvider.RpcSerProviderClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await updateSerProvider.UpdateSerProviderAsync(serProviderRequest, headers);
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

        #region GetAllSerProvider
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.STabExpand = "is-expanded";
            ViewBag.SMenuActiveL = "active";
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
                    var allSerProviders = new RpcSerProvider.RpcSerProviderClient(channel);
                    var input = new ResSerProviderLookupModel { ResidenceId = residenceId?.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var serProviderList = await allSerProviders.GetAllSerProvidersAsync(input, headers);
                    await channel.ShutdownAsync();
                    ViewBag.SerProviderLists = serProviderList;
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

		#region DeleteServiceProvider
		[HttpGet]
        public async Task<IActionResult> DeleteServiceProvider(Guid sId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcSerProvider.RpcSerProviderClient(channel);
                    var input = new SerProviderLookupModel { SerProviderId = sId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteSerProviderAsync(input, headers);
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
    }
}
