using Google.Protobuf;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using Status = RMS.Utility.Models.Status;

namespace RMS.Web.Controllers
{
    public class SlotController : Controller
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
            Slot Slot = new Slot();

            #region MenuTab
            ViewBag.SlTabExpand = "is-expanded";
            ViewBag.SlMenuActiveA = "active";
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
					var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);
					var allFacility = new RpcFacility.RpcFacilityClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var input = new ResidenceFacilityLookupModel { ResidenceId = residenceId!.ToString() };
					var facilitiesList = await allFacility.GetAllFacilitiesByResidenceByIdAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.facilityLists = facilitiesList;
				}
			}
			catch (RpcException ex)
			{
				ViewBag.facilityLists = ex.Status.StatusCode;
			}
			#endregion



			if (sId != Guid.Empty)
            {
                try
                {

					



					using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var findSlotById = new RpcSlot.RpcSlotClient(channel);
                        var input = new SlotLookupModel { SlotId = sId.ToString() };
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var SlotRequest = await findSlotById.GetSlotByIdAsync(input, headers);
                        await channel.ShutdownAsync();

                        if (SlotRequest.Error == null)
                        {
                            Slot.SlotId = Guid.Parse(SlotRequest.SlotId);
                            Slot.SlotName = SlotRequest.SlotName;
                            Slot.From = SlotRequest.From;
                            Slot.To = SlotRequest.To;
                            Slot.People = SlotRequest.People;
                            Slot.Status = (Status)SlotRequest.Status;
                            if (Slot.Residence != null)
                            {
                                Slot.Residence = new Residence()
                                {
                                    ResidenceId = Slot.Residence.ResidenceId,
                                    ResidenceName = Slot.Residence.ResidenceName,
                                };
                            }
                        }
                        else
                        {
                            return RedirectToAction("List", "User", new { msg = "Invalid", Status = SlotRequest.Error.Message });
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

                    return RedirectToAction("List", "Slot", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
                }

            }

            return View(Slot);
        }

        [HttpPost]
        public async Task<IActionResult> Add(SlotVM Slot)
        {
            #region MenuTab
            ViewBag.SlTabExpand = "is-expanded";
            ViewBag.SlMenuActiveA = "active";
            #endregion

            var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

            try
            {
                if (Slot.SlotId == Guid.Empty)
                {
                    SlotRequest SlotRequest = new SlotRequest()
                    {
                        SlotName = Slot.SlotName,
                        From = Slot.From,
                        To = Slot.To,
                        People = Slot.People,
                        Status = (StatusModel)Slot.Status,
                        ResidenceId = residenceId?.ToString(),
						FacilityId = Slot.Facility.ToString()
                    };

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var addSlot = new RpcSlot.RpcSlotClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await addSlot.InsertSlotAsync(SlotRequest, headers);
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

                    SlotRequest SlotRequest = new SlotRequest()
                    {
                        SlotId = Slot.SlotId.ToString(),
                        SlotName = Slot.SlotName,
                        From = Slot.From,
                        To = Slot.To,
                        People = Slot.People,
                        Status = (StatusModel)Slot.Status,
                    };

                    string? Status;
                    bool IsOk;

                    using (GrpcChannel channel = httpConnect.Initial())
                    {
                        var updateSlot = new RpcSlot.RpcSlotClient(channel);
                        var headers = new Metadata();
                        headers.Add("Authorization", $"Bearer {GetSessionData()}");
                        var reply = await updateSlot.UpdateSlotAsync(SlotRequest, headers);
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

                return RedirectToAction("Add", "Slot", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region GetAllSlot
        [HttpGet]
        public async Task<IActionResult> List(string msg, string Status)
        {
            #region MenuTab
            ViewBag.SlTabExpand = "is-expanded";
            ViewBag.SlMenuActiveL = "active";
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
                    var allSlots = new RpcSlot.RpcSlotClient(channel);
                    var input = new ResSlotLookupModel { ResidenceId = residenceId?.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var empty = new Empty();
                    var SlotList = await allSlots.GetAllSlotsAsync(input, headers);
                    await channel.ShutdownAsync();
                    ViewBag.SlotLists = SlotList;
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

                return RedirectToAction("List", "Slot", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }
        }
        #endregion

        #region DeleteSlot
        [HttpGet]
        public async Task<IActionResult> DeleteSlot(Guid sId)
        {
            try
            {
                string? Status;
                bool IsOk;

                using (GrpcChannel channel = httpConnect.Initial())
                {
                    var DeleteById = new RpcSlot.RpcSlotClient(channel);
                    var input = new SlotLookupModel { SlotId = sId.ToString() };
                    var headers = new Metadata();
                    headers.Add("Authorization", $"Bearer {GetSessionData()}");
                    var reply = await DeleteById.DeleteSlotAsync(input, headers);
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

                return RedirectToAction("List", "Slot", new { msg = "Invalid", Status = ex.Status.Detail + " " + "(" + ex.Status.StatusCode + ")" + " Internal Server Error." });
            }

        }
        #endregion

    }
}
