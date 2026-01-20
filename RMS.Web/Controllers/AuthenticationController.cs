using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMS.Utility.Models;
using RMS.Web.Utility;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RMS.Web.Controllers
{
	public class AuthenticationController : Controller
	{
		#region Private Properties
		private readonly AuthConfig _authConfig;
		HttpConnect httpConnect = new HttpConnect();
		#endregion

		#region Constructor
		public AuthenticationController(AuthConfig authConfig)
		{
			_authConfig = authConfig;
		}
		#endregion

		#region SignIn
		[HttpGet]
		[AllowAnonymous]
		public IActionResult SignIn(string returnUrl)
		{
			ViewBag.data = HttpContext.Session.GetObject(Session.UserName);

			if (ViewBag.data != null)
			{
				//string baseUrl = HttpContext.Request.GetDisplayUrl();
				return RedirectToAction("Index", "Dashboard");
			}
			else
			{
				return View(new UserVM()
				{
					ReturnUrl = returnUrl
				});
			}
		}

		[HttpPost]
		[AllowAnonymous]
		public async Task<IActionResult> SignIn(UserVM userVM)
		{
			#region Validation
			if (!ModelState.IsValid)
			{
				ViewBag.Errors = BadRequestModelState();
				return View();
			}

			if (string.IsNullOrEmpty(userVM.Email) || string.IsNullOrEmpty(userVM.PasswordHash))
			{
				List<string> errors = new List<string>();

				if (string.IsNullOrEmpty(userVM.Email))
				{
					ViewBag.Error = "Email Required";
					errors.Add(ViewBag.Error);
				}

				if (string.IsNullOrEmpty(userVM.PasswordHash))
				{
					ViewBag.Error = "Password Required";
					errors.Add(ViewBag.Error);
				}

				ViewBag.ErrorList = errors;

				if (errors.Count != 0)
				{
					return View(userVM);
				}
			}
			#endregion

			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var authClient = new RpcAuthentication.RpcAuthenticationClient(channel);
					var reply = await authClient.AuthenticateAsync(new AuthenticationRequest()
					{
						Email = userVM.Email,
						Password = userVM.PasswordHash
					});
					await channel.ShutdownAsync();

					if (reply.Error.IsOk)
					{
						HttpContext.Session.SetObject(Session.AccessToken, reply.AccessToken);
						HttpContext.Session.SetObject(Session.RefreshToken, reply.RefreshToken);

						var token = new JwtSecurityTokenHandler().ReadJwtToken(reply.AccessToken);
						if (_authConfig.AesSecret != null)
						{
							var userId = Decrypt(_authConfig.AesSecret, token.Claims.First(c => c.Type == "id").Value);
							var residenceId = Decrypt(_authConfig.AesSecret, token.Claims.First(c => c.Type == "residenceId").Value);
							var residenceName = Decrypt(_authConfig.AesSecret, token.Claims.First(c => c.Type == "residenceName").Value);
                            var userName = Decrypt(_authConfig.AesSecret, token.Claims.First(c => c.Type == "username").Value);
                            var role = token.Claims.First(c => c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/role").Value;

                            // Add to Session
                            HttpContext.Session.SetObject(Session.Id, userId);
							HttpContext.Session.SetObject(Session.ResidenceId, residenceId);
							HttpContext.Session.SetObject(Session.UserName, userName);
							HttpContext.Session.SetObject(Session.Role, role);
							HttpContext.Session.SetObject(Session.ResidenceName, residenceName);

                            #region WrongUrl Redirect to Login Page Cookie
                            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, userName) }, CookieAuthenticationDefaults.AuthenticationScheme);
							var principal = new ClaimsPrincipal(identity);
							var login = HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
							#endregion
						}

						if (!string.IsNullOrWhiteSpace(userVM.ReturnUrl))
						{
							return Redirect(userVM.ReturnUrl);
						}

						return RedirectToAction("Index", "Dashboard");
					}
					else
					{
						ViewBag.ErrorMessage = reply.Error.Message;
						//return RedirectToAction("Index", "Authentication");
						return View();
					}
				}

			}
			catch (RpcException ex)
			{
				ViewBag.ErrorMessage = ex.Status.StatusCode;
				ViewBag.ErrorDetail = ex.Status.Detail;
				return View();
			}
		}
		#endregion

		#region SignOut
		public IActionResult Logout()
		{
			var AuthLogin = HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
			HttpContext.SignOutAsync();
			//await HttpContext.SignOutAsync();

			HttpContext.Session.Clear();
			return RedirectToAction("SignIn", "Authentication");
		}
		#endregion

		#region ForgotPassword
		public IActionResult ForgotPassword()
		{
			return View();
		}

		[HttpPost]
		public async Task<IActionResult> ForgotPassword(ForgotPasswordVM forgotPasswordVM)
		{
			#region Validation
			if (!ModelState.IsValid)
			{
				ViewBag.Errors = BadRequestModelState();
				return View();
			}

			List<string> errors = new List<string>();

			if (string.IsNullOrEmpty(forgotPasswordVM.Email))
			{
				ViewBag.Error = "Email Required";
				errors.Add(ViewBag.Error);
			}

			ViewBag.ErrorList = errors;

			if (errors.Count != 0)
			{
				return View(forgotPasswordVM);
			}
			#endregion

			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var forgotPassword = new RpcAuthentication.RpcAuthenticationClient(channel);
					var reply = await forgotPassword.ForgotPasswordAsync(new()
					{
						Email = forgotPasswordVM.Email
					});
					await channel.ShutdownAsync();

					if (reply.Error.IsOk)
					{
						//ViewBag.SuccessMessage = reply.Response;                        
						ViewBag.SuccessMessage = "Reset password link sent to an your email.";
						return View();
					}
					else
					{
						ViewBag.ErrorMessage = reply.Response;
						return View();
					}
				}
			}
			catch (RpcException ex)
			{
				ViewBag.Error = ex.Status.StatusCode;
				ViewBag.Detail = ex.Status.Detail;
				return View();
			}
		}
		#endregion

		#region ResetPassword
		[HttpGet]
		public IActionResult ResetPassword(string? token)
		{
			ResetPasswordVM model = new() { Token = token };
			return View(model);
		}

		[HttpPost]
		public async Task<IActionResult> ResetPassword(ResetPasswordVM resetPasswordVM)
		{
			#region Validation
			if (!ModelState.IsValid)
			{
				ViewBag.Errors = BadRequestModelState();
				return View();
			}

			List<string> errors = new List<string>();

			if (string.IsNullOrEmpty(resetPasswordVM.PasswordHash))
			{
				ViewBag.Error = "Email Required";
				errors.Add(ViewBag.Error);
			}

			if (string.IsNullOrEmpty(resetPasswordVM.ConfirmPassword))
			{
				ViewBag.Error = "Email Required";
				errors.Add(ViewBag.Error);
			}

			if (resetPasswordVM.PasswordHash != resetPasswordVM.ConfirmPassword)
			{
				ViewBag.Error = "Password does not match.";
				errors.Add(ViewBag.Error);
			}

			ViewBag.ErrorList = errors;

			if (errors.Count != 0)
			{
				return View(resetPasswordVM);
			}
			#endregion

			try
			{
				var token = new JwtSecurityTokenHandler().ReadJwtToken(resetPasswordVM.Token);
				var userId = Decrypt(_authConfig.AesSecret!, token.Claims.First(c => c.Type == "id").Value);

				var tokenExpiryTime = TimeZoneInfo.ConvertTimeFromUtc(token.ValidTo, TimeZoneInfo.Local);
				if (tokenExpiryTime < TimeZoneInfo.ConvertTimeFromUtc(DateTime.Now, TimeZoneInfo.Local))
				{
					ViewBag.ErrorMessage = "Password reset link timeout. Please do it again.";
					return View();
				}

				using (GrpcChannel channel = httpConnect.Initial())
				{
					var resetPassword = new RpcAuthentication.RpcAuthenticationClient(channel);
					var headers = new Metadata();
					headers.Add("Authorization", $"Bearer {resetPasswordVM.Token}");
					var reply = await resetPassword.ResetPasswordAsync(new()
					{
						Id = userId,
						PasswordHash = resetPasswordVM.PasswordHash
					}, headers);
					await channel.ShutdownAsync();

					if (reply.Error.IsOk)
					{
						ViewBag.SuccessMessage = reply.Response;
						return View();
					}
					else
					{
						ViewBag.ErrorMessage = reply.Response;
						return View();
					}
				}
			}
			catch (RpcException ex)
			{
				ViewBag.Error = ex.Status.StatusCode;
				ViewBag.Detail = ex.Status.Detail;
				return View();
			}
		}
		#endregion

		#region ActivateAccount
		[HttpGet]
		public IActionResult ActivateAccount()
		{
			return View();
		}

		[HttpPost]
		public async Task<IActionResult> ActivateAccount(ActivateAccountVM activateAccountVM)
		{
			#region Validation
			if (!ModelState.IsValid)
			{
				ViewBag.Errors = BadRequestModelState();
				return View();
			}

			List<string> errors = new List<string>();

			if (activateAccountVM.PasswordHash != activateAccountVM.ConfirmPasswordHash)
			{
				ViewBag.Error = "Password does not match.";
				errors.Add(ViewBag.Error);
			}

			if (string.IsNullOrEmpty(activateAccountVM.Email))
			{
				ViewBag.Error = "Email Required";
				errors.Add(ViewBag.Error);
			}

			if (string.IsNullOrEmpty(activateAccountVM.PasswordHash))
			{
				ViewBag.Error = "Password Required";
				errors.Add(ViewBag.Error);
			}

			if (string.IsNullOrEmpty(activateAccountVM.ConfirmPasswordHash))
			{
				ViewBag.Error = "Confirm Password Required";
				errors.Add(ViewBag.Error);
			}

			if (string.IsNullOrEmpty(activateAccountVM.Otp))
			{
				ViewBag.Error = "Verification Code Required";
				errors.Add(ViewBag.Error);
			}

			ViewBag.ErrorList = errors;

			if (errors.Count != 0)
			{
				return View(activateAccountVM);
			}
			#endregion

			try
			{
				using (GrpcChannel channel = httpConnect.Initial())
				{
					var activateAcc = new RpcAuthentication.RpcAuthenticationClient(channel);
					var reply = await activateAcc.AccountActivateAsync(new()
					{
						Email = activateAccountVM.Email,
						PasswordHash = activateAccountVM.PasswordHash,
						Otp = activateAccountVM.Otp
					});
					await channel.ShutdownAsync();

					if (reply.Error.IsOk)
					{
						ViewBag.SuccessMessage = reply.Response;
						return View();
					}
					else
					{
						ViewBag.ErrorMessage = reply.Response;
						return View();
					}
				}

			}
			catch (RpcException ex)
			{
				ViewBag.ErrorMessage = ex.Status.StatusCode;
				ViewBag.ErrorDetail = ex.Status.Detail;
				return View();
			}
		}
		#endregion

		#region RefreshTokenGenerator
		public async Task<IActionResult> RefreshToken()
		{
			var refreshtoken = HttpContext.Session.GetObject(Session.RefreshToken);
			var userId = HttpContext.Session.GetObject(Session.Id);
			if (refreshtoken != null & userId != null)
				try
				{
					using (GrpcChannel channel = httpConnect.Initial())
					{
						var authClient = new RpcAuthentication.RpcAuthenticationClient(channel);
						var response = await authClient.RefreshTokenAsync(new AuthenticationRequest()
						{
							Id = userId?.ToString(),
							RefreshToken = refreshtoken?.ToString()
						});
						await channel.ShutdownAsync();

						if (response.Error != null)
						{
							HttpContext.Session.Clear();

							HttpContext.Session.SetObject(Session.AccessToken, response.AccessToken);
							HttpContext.Session.SetObject(Session.RefreshToken, response.RefreshToken);
							return RedirectToAction("Index", "Home", new { Message = "Generated Successfully" });
						}
						else
						{
							return RedirectToAction("Index", "Home", new { Message = "Something Went Wrong" });
						}
					}
				}
				catch (RpcException ex)
				{
					var ErrorMessage = ex.Status.StatusCode;
					var ErrorDetail = ex.Status.Detail;

					return RedirectToAction("Index", "Home", new { Message = ErrorMessage, Detail = ErrorDetail });
				}
			else
				return RedirectToAction("Index", "Authentication");
		}
		#endregion

		#region ModelState Validator
		private ErrorResponse BadRequestModelState()
		{
			IEnumerable<string> errorMessages = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage));
			return new ErrorResponse(errorMessages);
		}
		#endregion

		#region Decrypt
		private string Decrypt(string key, string encryptedBase64)
		{
			var keyBytes = Encoding.UTF8.GetBytes(
				Convert.ToBase64String(Encoding.UTF8.GetBytes(key)).Substring(0, 32)
			);
			var encryptedUtf8 = Convert.FromBase64String(encryptedBase64);
			var encrypted = Encoding.UTF8.GetString(encryptedUtf8);
			var splits = encrypted.Split("::");

			var cryptText = Convert.FromBase64String(splits[0]);
			var ivBytes = Encoding.UTF8.GetBytes(splits[1]);

			using (Aes aes = Aes.Create())
			{
				aes.KeySize = 256;
				aes.Mode = CipherMode.CBC;

				using (var decryptor = aes.CreateDecryptor(keyBytes, ivBytes))
				{
					using (var stream = new MemoryStream(cryptText))
					{
						if (stream.Length > 0)
						{
							stream.Position = 0;
						}

						using (var crypto = new CryptoStream(stream, decryptor, CryptoStreamMode.Read))
						{
							using (var reader = new StreamReader(crypto, Encoding.UTF8))
							{
								return reader.ReadToEnd();
							}
						}
					}
				}
			}
		}
		#endregion
	}
}
