using Google.Protobuf;
using Grpc.Core;
using HandlebarsDotNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.GrpcService.Properties;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	public class UserService : RpcUser.RpcUserBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public UserService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region Insert
		[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
		[AllowAnonymous]
		public override async Task<UserResponse> InsertUser(UserRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Users.Where(x => x.Email == request.Email).FirstOrDefaultAsync();

				if (ifExists == null)
				{
					#region User Stuff

					User user = new User()
					{
						UserId = Guid.NewGuid(),
						FirstName = request.FirstName,
						LastName = request.LastName,
						DOB = request.DOB,
						Email = request.Email,
						Occupation = request.Occupation,
						Nationality = (Nationality)request.Nationality,
						Gender = (Gender)request.Gender,
						Status = Status.Pending,
						//PasswordHash = passwordHash, // This process goes Account Activation Section
						NRIC = request.NRIC,
						Passport = request.Passport,
						PhoneNumber = request.PhoneNumber,
						ProfilePicture = request.ProfilePicture.ToByteArray(),
						CreatedBy = request.CreatedBy,
						BankName = request.BankName,
						AccountHolderName = request.AccountHolderName,
						AccountNumber = request.AccountNumber,
						RegisteredIP = request.RegisteredIP,
						RegisteredHostName = request.RegisteredHostName,
						Terms = request.Terms,
						ParkingLotNo = request.ParkingLotNo,
						DateCreated = DateTime.Now
					};

					if (request.Role != null)
					{
						List<AccountRole> accountRoles = new List<AccountRole>();
						foreach (var role in request.Role)
						{
							accountRoles.Add((AccountRole)role);
						}
						user.Role = accountRoles;
					}

					if (request.ResidenceId != null)
					{
						var residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
						if (residence != null)
						{
							user.Residence = residence;
						}
					}

					_db.Users.Add(user);
					await _db.SaveChangesAsync();

					#endregion

					#region Email Stuff
					//Genarate Random Password
					Random generator = new Random();
					var otp = generator.Next(0, 999999).ToString("D6");
					var name = request.FirstName + request.LastName;

					var template = Resources.register;
					var handlebars = Handlebars.Compile(template)(new
					{
						Name = name,
						OTP = otp
					});

					SendEmailVM sendMail = new()
					{
						Name = name,
						UserId = user.UserId,
						Otp = Convert.ToInt32(otp),
						Email = request.Email,
						Purpose = EmailPurpose.Registration,
						Type = OtpType.Email,
						Template = template,
						Handlebars = handlebars
					};

					var emailResponse = SendEmail.Email(sendMail);

					OtpTracker otpTracker = new()
					{
						OtpTrackerId = emailResponse.OtpTrackerId,
						User = emailResponse.User,
						Code = emailResponse.Code,
						FromEmail = emailResponse.FromEmail,
						ToEmail = emailResponse.ToEmail,
						Purpose = emailResponse.Purpose,
						IsSendBy = emailResponse.IsSendBy,
						CcList = emailResponse.CcList,
						IsSend = emailResponse.IsSend,
						IsExpired = emailResponse.IsExpired,
						DateCreated = emailResponse.DateCreated,
						Error = emailResponse.Error,
						Context = emailResponse.Context
					};

					var usr = await _db.Users.Where(x => x.UserId == user.UserId).FirstOrDefaultAsync();
					otpTracker.User = usr;

					_db.OtpTrackers.Add(otpTracker);
					await _db.SaveChangesAsync();
					#endregion

					return await Task.FromResult(new UserResponse
					{
						IsOk = true,
						Response = $"Welcome {request.FirstName + request.LastName}. You're registered successfully. Please check your email & follow the instructions."
					});
				}
				else
				{
					return await Task.FromResult(new UserResponse
					{
						IsOk = false,
						Error = new() { Message = $"Email-Id Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UserResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region Update
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<UserResponse> UpdateUser(UserRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Users.Where(x => x.UserId == Guid.Parse(request.UserId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if (request.FirstName != null)
						ifExists.FirstName = request.FirstName;
					else ifExists.FirstName = ifExists.FirstName;

					if (request.LastName != null)
						ifExists.LastName = request.LastName;
					else ifExists.LastName = ifExists.LastName;

					if (request.Email != null)
						ifExists.Email = request.Email;
					else ifExists.Email = ifExists.Email;

					if (request.DOB != null)
						ifExists.DOB = request.DOB;
					else ifExists.DOB = ifExists.DOB;

					if (request.Occupation != null)
						ifExists.Occupation = request.Occupation;
					else ifExists.Occupation = ifExists.Occupation;

					if ((Nationality)request.Nationality != Nationality.Annulled)
						ifExists.Nationality = (Nationality)request.Nationality;
					else ifExists.Nationality = ifExists.Nationality;

					if ((Gender)request.Gender != Gender.Blank)
						ifExists.Gender = (Gender)request.Gender;
					else ifExists.Gender = ifExists.Gender;

					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					if (request.NRIC != null)
						ifExists.NRIC = request.NRIC;
					else ifExists.NRIC = ifExists.NRIC;

					if (request.Passport != null)
						ifExists.Passport = request.Passport;
					else ifExists.Passport = ifExists.Passport;

					if (request.PhoneNumber != null)
						ifExists.PhoneNumber = request.PhoneNumber;
					else ifExists.PhoneNumber = ifExists.PhoneNumber;

					if (request.BankName != null)
						ifExists.BankName = request.BankName;
					else ifExists.BankName = ifExists.BankName;

					if (request.AccountHolderName != null)
						ifExists.AccountHolderName = request.AccountHolderName;
					else ifExists.AccountHolderName = ifExists.AccountHolderName;

					if (request.AccountNumber != null)
						ifExists.AccountNumber = request.AccountNumber;
					else ifExists.AccountNumber = ifExists.AccountNumber;


					if (request.ProfilePicture.Count() != 0)
						ifExists.ProfilePicture = request.ProfilePicture.ToByteArray();
					else ifExists.ProfilePicture = ifExists.ProfilePicture;

					if (request.Role != null)
					{
						List<AccountRole> accountRoles = new List<AccountRole>();
						foreach (var role in request.Role)
						{
							accountRoles.Add((AccountRole)role);
						}
						ifExists.Role = accountRoles;
					}

					if (request.ModifiedBy != null)
						ifExists.ModifiedBy = Guid.Parse(request.ModifiedBy);
					else ifExists.ModifiedBy = ifExists.ModifiedBy;

					if (request.ModifiedIP != null)
						ifExists.ModifiedIP = request.ModifiedIP;
					else ifExists.ModifiedIP = ifExists.ModifiedIP;

					if (request.ParkingLotNo != null)
						ifExists.ParkingLotNo = request.ParkingLotNo;
					else ifExists.ParkingLotNo = ifExists.ParkingLotNo;

					if (request.ModifiedHostName != null)
						ifExists.ModifiedHostName = request.ModifiedHostName;
					else ifExists.ModifiedHostName = ifExists.ModifiedHostName;

					ifExists.ModifiedCount = ifExists.ModifiedCount + 1;
					ifExists.DateModified = DateTime.Now;

					if (request.ResidenceId != null)
					{
						var residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
						if (residence != null)
						{
							ifExists.Residence = residence;
						}
					}
					else { ifExists.Residence = ifExists.Residence; }

					_db.Users.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new UserResponse
					{
						IsOk = true,
						Response = $"Hi {request.FirstName}. You're profile updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new UserResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating User profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UserResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetUserById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<UserRequest> GetUserById(UserLookupModel request, ServerCallContext context)
		{
			try
			{
				UserRequest userRequest = new();
				var ifExists = await _db.Users.Where(i => i.UserId == Guid.Parse(request.UserId)).Include(u => u.Units).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					userRequest.UserId = ifExists.UserId.ToString();
					userRequest.FirstName = ifExists.FirstName;
					userRequest.LastName = ifExists.LastName;
					userRequest.Email = ifExists.Email;
					userRequest.NRIC = ifExists.NRIC;
					userRequest.Passport = ifExists.Passport;
					userRequest.PhoneNumber = ifExists.PhoneNumber;
					userRequest.Status = (StatusModel)ifExists.Status;
					userRequest.DOB = ifExists.DOB;
					userRequest.Gender = (GenderModel)ifExists.Gender;
					userRequest.Nationality = (NationalityModel)ifExists.Nationality;
					userRequest.Occupation = ifExists.Occupation;
					userRequest.BankName = ifExists.BankName;
					userRequest.AccountNumber = ifExists.AccountNumber;
					userRequest.AccountHolderName = ifExists.AccountHolderName;
					userRequest.ParkingLotNo = ifExists.ParkingLotNo;

					if (ifExists.Residence != null)
					{
						userRequest.ResidenceId = ifExists.Residence.ResidenceId.ToString();
						userRequest.ResidenceName = ifExists.Residence.ResidenceName;
					}


					if (ifExists.Role != null)
					{
						List<AccountRoleModel> accountRoles = new();
						foreach (var role in ifExists.Role)
						{
							accountRoles.Add((AccountRoleModel)role);
						}
						userRequest.Role.Add(accountRoles);
					}
					return await Task.FromResult(userRequest);
				}
				else
				{
					userRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(userRequest);
				}
			}
			catch (Exception ex)
			{
				UserRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
        #endregion

        #region GetAllUsers
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<UsersList> GetAllUsers(Empty request, ServerCallContext context)
		{
			UsersList obj = new UsersList();
			try
			{
				List<UserRequest> userList = new List<UserRequest>();
				var users = await _db.Users.Where(x => x.Residence != null).Include(u => u.Units).ToListAsync();

				if (users.Count != 0)
				{
					foreach (var user in users)
					{
                        UserRequest userRequest = new UserRequest()
						{
							UserId = user.UserId.ToString(),
							FirstName = user.FirstName,
							LastName = user.LastName,
							Email = user.Email,
							NRIC = user.NRIC,
							Passport = user.Passport,
							PhoneNumber = user.PhoneNumber,
							ProfilePicture = ByteString.CopyFrom(user.ProfilePicture),
							Status = (StatusModel)user.Status,
							DOB = user.DOB,
							Gender = (GenderModel)user.Gender,
							Nationality = (NationalityModel)user.Nationality,
							Occupation = user.Occupation,
							BankName = user.BankName,
							AccountNumber = user.AccountNumber,
							AccountHolderName = user.AccountHolderName,
							ParkingLotNo = user.ParkingLotNo,
							ResidenceId = user!.Residence!.ResidenceId.ToString(),
						};

						if (user.Role != null)
						{
							List<AccountRoleModel> accountRoles = new List<AccountRoleModel>();
							foreach (var role in user.Role)
							{
								accountRoles.Add((AccountRoleModel)role);
							}
							userRequest.Role.Add(accountRoles);
						}

						userList.Add(userRequest);
					}
					obj.Items.AddRange(userList);
					return await Task.FromResult(obj);
				}
				else
				{
					obj.Error = new()
					{
						Message = "No record found",
						Code = Convert.ToInt32(HttpStatusCode.NoContent),
						IsOk = false
					};
					return await Task.FromResult(obj);
				}
			}
			catch (Exception ex)
			{
				obj.Error = new()
				{
					Message = ex.Message + " " + ex.InnerException?.Message,
					Code = Convert.ToInt32(HttpStatusCode.InternalServerError),
					IsOk = false
				};
				return await Task.FromResult(obj);
			}
		}
		#endregion

		#region GetAllUsers
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<UsersList> GetAllResidentUsers(ResidenceUserLookupModel request, ServerCallContext context)
		{
			UsersList obj = new UsersList();
			try
			{
				List<UserRequest> userList = new List<UserRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var users = await _db.Users.Where(x => x.Residence == residence).Include(u => u.Units).ToListAsync();

				if (users.Count != 0)
				{
					foreach (var user in users)
					{
						UserRequest userRequest = new UserRequest()
						{
							UserId = user.UserId.ToString(),
							FirstName = user.FirstName,
							LastName = user.LastName,
							Email = user.Email,
							NRIC = user.NRIC,
							Passport = user.Passport,
							PhoneNumber = user.PhoneNumber,
							ProfilePicture = ByteString.CopyFrom(user.ProfilePicture),
							Status = (StatusModel)user.Status,
							DOB = user.DOB,
							Gender = (GenderModel)user.Gender,
							Nationality = (NationalityModel)user.Nationality,
							Occupation = user.Occupation,
							BankName = user.BankName,
							AccountNumber = user.AccountNumber,
							AccountHolderName = user.AccountHolderName,
							ParkingLotNo = user.ParkingLotNo
						};

						if (user.Role != null)
						{
							List<AccountRoleModel> accountRoles = new List<AccountRoleModel>();
							foreach (var role in user.Role)
							{
								accountRoles.Add((AccountRoleModel)role);
							}
							userRequest.Role.Add(accountRoles);
						}

						userList.Add(userRequest);
					}
					obj.Items.AddRange(userList);
					return await Task.FromResult(obj);
				}
				else
				{
					obj.Error = new()
					{
						Message = "No record found",
						Code = Convert.ToInt32(HttpStatusCode.NoContent),
						IsOk = false
					};
					return await Task.FromResult(obj);
				}
			}
			catch (Exception ex)
			{
				obj.Error = new()
				{
					Message = ex.Message + " " + ex.InnerException?.Message,
					Code = Convert.ToInt32(HttpStatusCode.InternalServerError),
					IsOk = false
				};
				return await Task.FromResult(obj);
			}
		}
		#endregion

		#region DeleteUser
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<UserResponse> DeleteUser(UserLookupModel request, ServerCallContext context)
		{
			var ifExists = await _db.Users.Where(x => x.UserId == Guid.Parse(request.UserId)).FirstOrDefaultAsync();

			if (ifExists == null)
				return await Task.FromResult(new UserResponse()
				{
					IsOk = false,
					Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
				});

			try
			{
				var otpList = await _db.OtpTrackers.Where(x => x.User == ifExists).ToListAsync();
				if (otpList != null)
				{
					_db.OtpTrackers.RemoveRange(otpList);
					await _db.SaveChangesAsync();
				}

				_db.Users.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new UserResponse
				{
					IsOk = true,
					Response = $"User Profile deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UserResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
