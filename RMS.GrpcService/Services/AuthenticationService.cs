using Grpc.Core;
using HandlebarsDotNet;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Authenticator;
using RMS.GrpcService.Context;
using RMS.GrpcService.Properties;
using RMS.Utility.HashPassword;
using RMS.Utility.Models;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class AuthenticationService : RpcAuthentication.RpcAuthenticationBase
	{
		#region Private Properties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public AuthenticationService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region App Stuff

		#region Login & AccessTokenGenerate
		public override async Task<AppAuthenticationResponse> AppUserAuthenticate(AuthenticationRequest request, ServerCallContext context)
		{
			try
			{
				var isroll = false;
				var checkUser = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (checkUser == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				if (checkUser.PasswordHash == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Activate Your Account First", Code = (int)HttpStatusCode.NotFound, IsOk = false } };



				var verified = PasswordHasherRegistry.VerifyHash(request.Password, checkUser.PasswordHash != null ? checkUser.PasswordHash : "", out _);
				if (!verified)
					return await Task.FromResult(new AppAuthenticationResponse() { Error = new() { Message = "Password not match", Code = (int)HttpStatusCode.NotFound, IsOk = false } });

				if (checkUser.Role != null)
					foreach (var item in checkUser.Role)
					{
						if (item != AccountRole.User & item != AccountRole.SecurityGuard & item != AccountRole.Technician)
						{
							return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Web app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };
						}
					}

				AuthenticationRequest tokenGen = new AuthenticationRequest()
				{
					AccessTokenSecret = _authConfig.AccessTokenSecret,
					AesSecret = _authConfig.AesSecret,
					AccesTokenExpirationMinutes = _authConfig.AccesTokenExpirationMinutes,
					Issuer = _authConfig.Issuer,
					Audience = _authConfig.Audience,
					UserName = checkUser?.FirstName + checkUser?.LastName,
					RefreshTokenSecret = _authConfig.RefreshTokenSecret,
					RefreshTokenExpirationMinutes = _authConfig.RefreshTokenExpirationMinutes,
					Id = checkUser?.UserId.ToString(),
					ResidenceId = checkUser?.Residence?.ResidenceId.ToString()
				};

				if (checkUser?.Role != null)
				{
					List<AccountRoleModel> roles = new List<AccountRoleModel>();
					foreach (var item in checkUser.Role)
					{
						if (item == AccountRole.User)
						{

							isroll = true;
						}
						if (item == AccountRole.SecurityGuard)
						{

							isroll = true;
						}
						if (item == AccountRole.Technician)
						{

							isroll = true;
						}

						roles.Add((AccountRoleModel)item);
					}
					tokenGen.Role.Add(roles);
				}

				var jwtToken = JwtAuthenticationManager.AppAuthenticate(tokenGen);

				if (isroll)
				{
					return await Task.FromResult(jwtToken);
				}
				else
				{
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Other app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				}


			}
			catch (Exception ex)
			{
				return new AppAuthenticationResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}

		public override async Task<AppAuthenticationResponse> AppGuardAuthenticate(AuthenticationRequest request, ServerCallContext context)
		{
			try
			{
				var isroll = false;
				var checkUser = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (checkUser == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				if (checkUser.PasswordHash == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Activate Your Account First", Code = (int)HttpStatusCode.NotFound, IsOk = false } };



				var verified = PasswordHasherRegistry.VerifyHash(request.Password, checkUser.PasswordHash != null ? checkUser.PasswordHash : "", out _);
				if (!verified)
					return await Task.FromResult(new AppAuthenticationResponse() { Error = new() { Message = "Password not match", Code = (int)HttpStatusCode.NotFound, IsOk = false } });

				if (checkUser.Role != null)
					foreach (var item in checkUser.Role)
					{
						if (item != AccountRole.User & item != AccountRole.SecurityGuard)
						{
							return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Web app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };
						}
					}

				AuthenticationRequest tokenGen = new AuthenticationRequest()
				{
					AccessTokenSecret = _authConfig.AccessTokenSecret,
					AesSecret = _authConfig.AesSecret,
					AccesTokenExpirationMinutes = _authConfig.AccesTokenExpirationMinutes,
					Issuer = _authConfig.Issuer,
					Audience = _authConfig.Audience,
					UserName = checkUser?.FirstName + checkUser?.LastName,
					RefreshTokenSecret = _authConfig.RefreshTokenSecret,
					RefreshTokenExpirationMinutes = _authConfig.RefreshTokenExpirationMinutes,
					Id = checkUser?.UserId.ToString()
				};

				if (checkUser?.Role != null)
				{
					List<AccountRoleModel> roles = new List<AccountRoleModel>();
					foreach (var item in checkUser.Role)
					{
						if (item == AccountRole.SecurityGuard)
						{

							isroll = true;
						}

						roles.Add((AccountRoleModel)item);
					}
					tokenGen.Role.Add(roles);
				}

				var jwtToken = JwtAuthenticationManager.AppAuthenticate(tokenGen);

				if (isroll)
				{
					return await Task.FromResult(jwtToken);
				}
				else
				{
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Other app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				}


			}
			catch (Exception ex)
			{
				return new AppAuthenticationResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}

		public override async Task<AppAuthenticationResponse> AppWorkerAuthenticate(AuthenticationRequest request, ServerCallContext context)
		{
			try
			{
				var isroll = false;
				var checkUser = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (checkUser == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				if (checkUser.PasswordHash == null)
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Activate Your Account First", Code = (int)HttpStatusCode.NotFound, IsOk = false } };



				var verified = PasswordHasherRegistry.VerifyHash(request.Password, checkUser.PasswordHash != null ? checkUser.PasswordHash : "", out _);
				if (!verified)
					return await Task.FromResult(new AppAuthenticationResponse() { Error = new() { Message = "Password not match", Code = (int)HttpStatusCode.NotFound, IsOk = false } });

				if (checkUser.Role != null)
					foreach (var item in checkUser.Role)
					{
						if (item != AccountRole.User & item != AccountRole.SecurityGuard)
						{
							return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Web app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };
						}
					}

				AuthenticationRequest tokenGen = new AuthenticationRequest()
				{
					AccessTokenSecret = _authConfig.AccessTokenSecret,
					AesSecret = _authConfig.AesSecret,
					AccesTokenExpirationMinutes = _authConfig.AccesTokenExpirationMinutes,
					Issuer = _authConfig.Issuer,
					Audience = _authConfig.Audience,
					UserName = checkUser?.FirstName + checkUser?.LastName,
					RefreshTokenSecret = _authConfig.RefreshTokenSecret,
					RefreshTokenExpirationMinutes = _authConfig.RefreshTokenExpirationMinutes,
					Id = checkUser?.UserId.ToString()
				};

				if (checkUser?.Role != null)
				{
					List<AccountRoleModel> roles = new List<AccountRoleModel>();
					foreach (var item in checkUser.Role)
					{
						roles.Add((AccountRoleModel)item);
					}
					tokenGen.Role.Add(roles);
				}

				var jwtToken = JwtAuthenticationManager.AppAuthenticate(tokenGen);

				if (isroll)
				{
					return await Task.FromResult(jwtToken);
				}
				else
				{
					return new AppAuthenticationResponse() { Error = new() { Message = "Please Login through the Other app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				}


			}
			catch (Exception ex)
			{
				return new AppAuthenticationResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}
		#endregion

		#endregion

		#region Login & AccessTokenGenerate
		public override async Task<AuthenticationResponse> Authenticate(AuthenticationRequest request, ServerCallContext context)
		{
			try
			{
				var checkUser = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (checkUser == null)
					return new AuthenticationResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				if (checkUser.PasswordHash == null)
					return new AuthenticationResponse() { Error = new() { Message = "Please Activate Your Account First", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				if (checkUser.Role != null)
					foreach (var item in checkUser.Role)
					{
						if (item == AccountRole.User || item == AccountRole.SecurityGuard)
						{
							return new AuthenticationResponse() { Error = new() { Message = "Please Login through the app.", Code = (int)HttpStatusCode.NotFound, IsOk = false } };
						}
					}

				var verified = PasswordHasherRegistry.VerifyHash(request.Password, checkUser.PasswordHash != null ? checkUser.PasswordHash : "", out _);
				if (!verified)
					return await Task.FromResult(new AuthenticationResponse() { Error = new() { Message = "Password not match", Code = (int)HttpStatusCode.NotFound, IsOk = false } });

				AuthenticationRequest tokenGen = new AuthenticationRequest()
				{
					AccessTokenSecret = _authConfig.AccessTokenSecret,
					AesSecret = _authConfig.AesSecret,
					AccesTokenExpirationMinutes = _authConfig.AccesTokenExpirationMinutes,
					Issuer = _authConfig.Issuer,
					Audience = _authConfig.Audience,
					UserName = checkUser?.FirstName + checkUser?.LastName,
					RefreshTokenSecret = _authConfig.RefreshTokenSecret,
					RefreshTokenExpirationMinutes = _authConfig.RefreshTokenExpirationMinutes,
					Id = checkUser?.UserId.ToString(),
                    //ResidenceId = checkUser?.Residence?.ResidenceId.ToString(),
                    //ResidenceName = checkUser?.Residence?.ResidenceName
                    ResidenceId = checkUser?.Residence == null ? "SuperAdmin" : checkUser?.Residence?.ResidenceId.ToString(),
                    ResidenceName = checkUser?.Residence == null ? "SuperAdmin" : checkUser?.Residence?.ResidenceName
                };

				if (checkUser?.Role != null)
				{
					List<AccountRoleModel> roles = new List<AccountRoleModel>();
					foreach (var item in checkUser.Role)
					{
						roles.Add((AccountRoleModel)item);
					}
					tokenGen.Role.Add(roles);
				}

				var jwtToken = JwtAuthenticationManager.Authenticate(tokenGen);

				return await Task.FromResult(jwtToken);
			}
			catch (Exception ex)
			{
				return new AuthenticationResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}
		#endregion

		#region ForgotPassword
		public override async Task<ForgotPasswordResponse> ForgotPassword(ForgotPasswordRequest request, ServerCallContext context)
		{
			try
			{
				var checkUser = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (checkUser == null)
					return new ForgotPasswordResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				var jwtToken = JwtAuthenticationManager.ResetPassword(new()
				{
					ForgotPasswordSecret = _authConfig.ForgotPasswordSecret,
					AesSecret = _authConfig.AesSecret,
					ForgotPasswordExpirationMinutes = _authConfig.ForgotPasswordExpirationMinutes,
					Issuer = _authConfig.Issuer,
					Audience = _authConfig.Audience,
					Email = checkUser?.Email,
					Id = checkUser?.UserId.ToString()
				});

				#region Email Stuff
				if (checkUser != null)
				{
					var name = checkUser.FirstName + checkUser.LastName;

					var template = Resources.forgotPassword;
					var handlebars = Handlebars.Compile(template)(new
					{
						Name = name,
						Link = jwtToken.AccessToken
					});

					using (var client = new SmtpClient("smtp.hostinger.com", 587))
					{
						client.Credentials = new NetworkCredential("yourAddress.com", "YourPassword");
						var from = new MailAddress("yourAddress.com", "RMS Registration");
						var to = new MailAddress(checkUser.Email != null ? checkUser.Email : "", name);
						using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(handlebars)))
						{
							using (var message = new MailMessage(from, to))
							{
								using (var view = new AlternateView(stream))
								{
									view.ContentType = new ContentType("text/html; charset=utf-8");
									message.Subject = $"RMS Reset Password";
									message.Body = "";
									message.AlternateViews.Add(view);
									client.Send(message);
								}
							}
						}
					}
				}
				#endregion

				return await Task.FromResult(jwtToken);
			}
			catch (Exception ex)
			{
				return new ForgotPasswordResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}
		#endregion

		#region ResetPassword
		public override async Task<ResetPasswordResponse> ResetPassword(ResetPasswordRequest request, ServerCallContext context)
		{
			try
			{
				var checkUser = await _db.Users.Where(x => x.UserId == Guid.Parse(request.Id)).FirstOrDefaultAsync();

				if (checkUser == null)
					return new ResetPasswordResponse() { Error = new() { Message = "Account does not exist", Code = (int)HttpStatusCode.NotFound, IsOk = false } };

				string passwordHash = PasswordHasherRegistry.GenerateHash(request.PasswordHash);

				checkUser.PasswordHash = passwordHash;
				checkUser.IsPasswordFormat = checkUser.IsPasswordFormat + 1;
				checkUser.LastPasswordUpdated = DateTime.Now;

				_db.Users.Update(checkUser);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new ResetPasswordResponse
				{
					Response = $"Welcome {checkUser.FirstName + checkUser.LastName}. Your password updated successfully. Please login.",
					Error = new() { IsOk = true }
				});
			}
			catch (Exception ex)
			{
				return new ResetPasswordResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}
		#endregion

		#region RefreshTokenGenerate
		public override async Task<AuthenticationResponse> RefreshToken(AuthenticationRequest request, ServerCallContext context)
		{
			try
			{
				var checkUser = await _db.Users.Where(x => x.UserId == Guid.Parse(request.Id)).FirstOrDefaultAsync();
				if (checkUser != null)
				{
					AuthenticationRequest tokenGen = new AuthenticationRequest()
					{
						AccessTokenSecret = _authConfig.AccessTokenSecret,
						AesSecret = _authConfig.AesSecret,
						AccesTokenExpirationMinutes = _authConfig.AccesTokenExpirationMinutes,
						Issuer = _authConfig.Issuer,
						Audience = _authConfig.Audience,
						UserName = checkUser?.FirstName + checkUser?.LastName,
						RefreshTokenSecret = _authConfig.RefreshTokenSecret,
						RefreshTokenExpirationMinutes = _authConfig.RefreshTokenExpirationMinutes,
						Id = checkUser?.UserId.ToString(),
						RefreshToken = request.RefreshToken
					};

					if (checkUser?.Role != null)
					{
						List<AccountRoleModel> roles = new List<AccountRoleModel>();
						foreach (var item in checkUser.Role)
						{
							roles.Add((AccountRoleModel)item);
						}
						tokenGen.Role.Add(roles);
					}

					var refreshTokenIsValid = JwtAuthenticationManager.RefreshToken(tokenGen);

					if (refreshTokenIsValid.Error.IsOk != false)
					{
						var jwtToken = JwtAuthenticationManager.Authenticate(tokenGen);

						return await Task.FromResult(jwtToken);
					}
					else
					{
						AuthenticationResponse authRes = new AuthenticationResponse()
						{
							Error = new() { Message = "Invalid User Credentials", Code = (int)HttpStatusCode.BadRequest, IsOk = false }
						};
						return await Task.FromResult(authRes);
					}


				}
				else
				{
					AuthenticationResponse authRes = new AuthenticationResponse()
					{
						Error = new() { Message = "Invalid User Credentials", Code = (int)HttpStatusCode.BadRequest, IsOk = false }
					};
					return await Task.FromResult(authRes);
				}
			}
			catch (Exception ex)
			{
				return new AuthenticationResponse()
				{
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				};
			}
		}
		#endregion

		#region ActivateAccount
		public override async Task<AccountActivateResponse> AccountActivate(AccountActivateRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					var otp = await _db.OtpTrackers.Where(x => x.User == ifExists &&
														  x.Purpose == EmailPurpose.Registration &&
														  x.IsSend == true &&
														  x.IsExpired == false).FirstOrDefaultAsync();

					if (otp != null)
					{
						if (otp.Code == Convert.ToInt32(request.Otp))
						{
							string passwordHash = PasswordHasherRegistry.GenerateHash(request.PasswordHash);

							ifExists.Status = Status.Active;
							ifExists.PasswordHash = passwordHash;
							ifExists.LastPasswordUpdated = DateTime.Now;

							_db.Users.Update(ifExists);
							await _db.SaveChangesAsync();

							otp.IsExpired = true;
							otp.DateUpdated = DateTime.Now;

							_db.OtpTrackers.Update(otp);
							await _db.SaveChangesAsync();

							return await Task.FromResult(new AccountActivateResponse
							{
								Response = $"Welcome {ifExists.FirstName + ifExists.LastName}. Your account activated successfully. Please login.",
								Error = new() { IsOk = true }
							});
						}
						else
						{
							return await Task.FromResult(new AccountActivateResponse
							{
								Response = $"Invalid Verification Code.",
								Error = new() { IsOk = false }
							});
						}
					}
					else
					{
						return await Task.FromResult(new AccountActivateResponse
						{
							Response = $"Your Account Already Activated.",
							Error = new() { IsOk = false }
						});
					}
				}
				else
				{
					return await Task.FromResult(new AccountActivateResponse
					{
						Response = $"Email-Id does not Exist.",
						Error = new() { IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountActivateResponse
				{
					Response = ex.Message,
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region DeviceToken
		public override async Task<DeviceTokenResponse> AppDeviceTokenUpdate(DeviceTokenRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Users.Where(x => x.UserId == Guid.Parse(request.UserId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					ifExists.DeviceToken = request.DeviceToken;
					await _db.SaveChangesAsync();


					return await Task.FromResult(new DeviceTokenResponse
						{
							Response = $"Pushnotification Activated.",
							Error = new() { IsOk = false }
						});
					 
				}
				else
				{
					return await Task.FromResult(new DeviceTokenResponse
					{
						Response = $"User-Id does not Exist.",
						Error = new() { IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new DeviceTokenResponse
				{
					Response = ex.Message,
					Error = new() { Message = ex.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

	}
}
