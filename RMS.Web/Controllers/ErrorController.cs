using Microsoft.AspNetCore.Mvc;

namespace RMS.Web.Controllers
{
	public class ErrorController : Controller
	{
		[HttpGet]
		public IActionResult PermissionDenied(string msg, string Status)
		{
			TempData["Error"] = Status;
			return View();
		}

		[HttpGet]
		public IActionResult Unknown(string msg, string Status)
		{
			TempData["Error"] = Status;
			return View();
		}

		[HttpGet]
		public IActionResult Unauthenticated(string msg, string Status)
		{
			TempData["Error"] = Status;
			return View();
		}
	}
}
