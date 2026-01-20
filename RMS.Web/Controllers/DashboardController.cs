using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using System.Security.Cryptography;

namespace RMS.Web.Controllers
{
    public class DashboardController : Controller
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

        public async Task<IActionResult> Index()
        {
            var role = HttpContext.Session.GetObject(Session.Role);
            ViewBag.ResidenceName = HttpContext.Session.GetObject(Session.ResidenceName);
            ViewBag.Role = role?.ToString();
			var residenceId = HttpContext.Session.GetObject(Session.ResidenceId);

			if (role != null && role.ToString() == "SuperAdministrator")
            {
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var requestSA = new RpcDashboard.RpcDashboardClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var empty = new Empty();
					var replySA = await requestSA.SuperAdminProviderAsync(empty, headers);
					await channel.ShutdownAsync();
					ViewBag.SuperAdmin = replySA;
				}
			}

			if (role != null && role.ToString() == "ManagementAdmin")
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var request = new RpcDashboard.RpcDashboardClient(channel);
					var input = new DResidenceLookupModel { ResidenceId = residenceId?.ToString() };
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {GetSessionData()}");
					var reply = await request.ManagementAdminProviderAsync(input, headers);
					await channel.ShutdownAsync();
					ViewBag.ManagementAdmin = reply;
				}
			}

			return View();
        }
    }
}
