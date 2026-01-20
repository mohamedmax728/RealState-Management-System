using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
    public class BuildingController : Controller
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
        public async Task<IActionResult> Add(string msg, string Status, Guid bId)
        {
            BuildingVM building = new BuildingVM();

            #region MenuTab
            ViewBag.BTabExpand = "is-expanded";
            ViewBag.BMenuActiveA = "active";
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

            if (bId != Guid.Empty)
            {
                try
                {
                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var findBuildingById = new RpcBuilding.RpcBuildingClient(channel);
                        var input = new BuildingLookupModel { BuildingId = bId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var Building = await findBuildingById.GetBuildingByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (Building.Error == null)
                        {
                            building.BuildingId = Guid.Parse(Building.BuildingId);
                            building.BuildingName = Building.BuildingName;
                            building.BuildingPrefix = Building.BuildingPrefix;
                            building.TotalFloor = Building.TotalFloor;
                            building.UnitPerFloor = Building.UnitPerFloor;
                            building.Description = Building.Description;
                            building.Status = (Status)Building.Status;
                        }
                        else
                        {
                            return RedirectToAction("List", "User", new { msg = "Invalid", Status = Building.Error.Message });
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

            return View(building);
        }

        [HttpPost]
        public async Task<IActionResult> Add(BuildingVM buildingVM)
        {
            #region MenuTab
            ViewBag.BTabExpand = "is-expanded";
            ViewBag.BMenuActiveA = "active";
            #endregion

            try
            {
                if (buildingVM.BuildingId == Guid.Empty)
                {
                    BuildingRequest BuildingRequest = new BuildingRequest()
                    {
                        BuildingName = buildingVM.BuildingName,
                        BuildingPrefix = buildingVM.BuildingPrefix,
                        TotalFloor = buildingVM.TotalFloor,
                        UnitPerFloor = buildingVM.UnitPerFloor,
                        Description = buildingVM.Description,
                        Status = (StatusModel)buildingVM.Status,
                    };

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addBuilding = new RpcBuilding.RpcBuildingClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addBuilding.InsertBuildingAsync(BuildingRequest, headers);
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

                    BuildingRequest BuildingRequest = new BuildingRequest()
                    {
                        BuildingId = buildingVM.BuildingId.ToString(),
                        BuildingName = buildingVM.BuildingName,
                        BuildingPrefix = buildingVM.BuildingPrefix,
                        TotalFloor = buildingVM.TotalFloor,
                        UnitPerFloor = buildingVM.UnitPerFloor,
                        Description = buildingVM.Description,
                        Status = (StatusModel)buildingVM.Status,
                    };

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var updateBuilding = new RpcBuilding.RpcBuildingClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await updateBuilding.UpdateBuildingAsync(BuildingRequest, headers);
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

                return RedirectToAction("Add", "Building", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region GetAllBuilding
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.BTabExpand = "is-expanded";
            ViewBag.BMenuActiveL = "active";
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
                    var allBuilding = new RpcBuilding.RpcBuildingClient(channel);
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var BuildingList = await allBuilding.GetAllBuildingsAsync(empty, headers);
                    await channel.ShutdownAsync();
                    ViewBag.BuildingLists = BuildingList;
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

                return RedirectToAction("List", "Building", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region DeleteBuilding
        [HttpGet]
        public async Task<IActionResult> DeleteBuilding(Guid bId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcBuilding.RpcBuildingClient(channel);
                    var input = new BuildingLookupModel { BuildingId = bId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteBuildingAsync(input, headers);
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

                return RedirectToAction("List", "Building", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }

        }
        #endregion
    }
}
