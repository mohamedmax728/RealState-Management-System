using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using System.Data;
using System.Net;

namespace RMS.GrpcService.Services
{
	public class AccountsService : RpcAccounts.RpcAccountsBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public AccountsService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertAccounts
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AccountsResponse> InsertAccounts(AccountsRequest request, ServerCallContext context)
		{
			try
			{
				#region Accounts Stuff
				var user = new User();
				var residence = new Residence();
				var unit = new Unit();
				SendNotification notification = new SendNotification();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				if (request.UnitId != null)
				{
						unit = await _db.Units.FindAsync(Guid.Parse(request.UnitId));
					 	user = await _db.Users.FindAsync(unit!.User!.UserId);

						Accounts accounts = new Accounts()
						{
							AccountsId = Guid.NewGuid(),
							CreatedByUserId = Guid.Parse(request.CreatedByUserId),
							Unit = unit,
							Residence = residence,
							FeeTitle = request.FeeTitle,
							Fees = request.Fees,
							Repeat = request.Repeat,
							SendDate = request.SendDate,
							Description = request.Description,
							PaymentStatus = (PaymentStatus)request.PaymentStatus,
							BillFor = (Bill)request.PaymentFor,
							DateCreated = DateTime.Now
						};

					if (request.PaymentFor == BillModel.FacilityDepositFees)
					{
						accounts.PaymentStatus = PaymentStatus.Deposit;
					}
					if (request.PaymentFor == BillModel.FacilityUsageFees)
					{
						accounts.PaymentStatus = PaymentStatus.NotPaid;
					}
					if (request.PaymentFor == BillModel.Renovation || request.PaymentFor == BillModel.MoveOut || request.PaymentFor == BillModel.MoveIn || request.PaymentFor == BillModel.FacilityDepositFees)
                    {
						accounts.PaymentProof = request.PaymentProof.ToArray();

					}
                    _db.Accounts.Add(accounts);
						await _db.SaveChangesAsync();
						_ = notification.HitNotification(user!.DeviceToken!, request.FeeTitle+" : "+ request.Fees, request.Description);
					 
				}

				#endregion

				return await Task.FromResult(new AccountsResponse
				{
					IsOk = true,
					Response = $"Accounts record created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateAccounts
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<AccountsResponse> UserStatusUpdateAccounts(AccountsRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).Include(i => i.User).Include(i => i.Unit).FirstOrDefaultAsync();
				SendNotification notification = new SendNotification();
				if (ifExists != null)
				{
					  
						ifExists.VerifiedAdminStatus = AdminpaymentStatus.PaymentRequested;
						ifExists.IsClose = false;					 
						ifExists.PaymentProof = request.PaymentProof.ToArray();

					 
					_db.Accounts.Update(ifExists);
						await _db.SaveChangesAsync();

						 

						 
					 




					return await Task.FromResult(new AccountsResponse
					{
						IsOk = true,
						Response = $"Thnak you for submit your payment and soon it will be verified by Admin."
					});
				}
				else
				{
					return await Task.FromResult(new AccountsResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Accounts.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateAccounts
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<AccountsResponse> AdminStatusUpdateAccounts(AccountsRequest request, ServerCallContext context)
			{
			try
			{
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).Include(i => i.User).Include(i => i.Unit).FirstOrDefaultAsync();
				SendNotification notification = new SendNotification();
				if (ifExists != null)
				{
					if (request.AdminpaymentStatus == AdminpaymentStatusModel.PaymentVerified)
					{
						if ((Bill)ifExists.BillFor == Bill.Maintenance)
						{

							ifExists.PaymentStatus = PaymentStatus.Paid;
						}
						if ((Bill)ifExists.BillFor == Bill.Renovation || (Bill)ifExists.BillFor == Bill.MoveOut || (Bill)ifExists.BillFor == Bill.MoveIn)
						{

							ifExists.PaymentStatus = PaymentStatus.Refunded;
						}
						if ((Bill)ifExists.BillFor == Bill.FacilityDepositFees)
						{

							ifExists.PaymentStatus = PaymentStatus.Refunded;
						}
						if ((Bill)ifExists.BillFor == Bill.FacilityUsageFees)
						{

							ifExists.PaymentStatus = PaymentStatus.Paid;
						}
						if ((Bill)ifExists.BillFor == Bill.Panality)
						{

							ifExists.PaymentStatus = PaymentStatus.Paid;
						}
						ifExists.VerifiedAdminStatus = (AdminpaymentStatus)request.AdminpaymentStatus;
						ifExists.IsClose = true;
						ifExists.DateModified = DateTime.Now;

						_db.Accounts.Update(ifExists);
						await _db.SaveChangesAsync();

						//Send Notification

						var ifExistss = await _db.Units.Where(x => x.UnitId ==  ifExists!.Unit!.UnitId).Include(u => u.User).FirstOrDefaultAsync();

						if (ifExistss != null)
						{
							OwnerTenantIfo unitRequest = new();

							//Owner Info

							var owner = await _db.Users.Where(i => i.UserId == ifExistss.User!.UserId).FirstOrDefaultAsync();

							if (owner != null)
							{
								var user = await _db.Users.Where(i => i.UserId == owner.UserId).FirstOrDefaultAsync();

								_ = notification.HitNotification(user!.DeviceToken!, "Accounts Status", "Your Accounts Status is " + (PaymentStatus)request.PaymentStatus);
							}


							//Tentend
							var Tenant = await _db.Users.Where(i => i.UserId == ifExistss!.Tenant!).FirstOrDefaultAsync();

							if (Tenant != null)
							{
								var user = await _db.Users.Where(i => i.UserId == Tenant.UserId).FirstOrDefaultAsync();

								_ = notification.HitNotification(user!.DeviceToken!, "Accounts Status", "Your Accounts Status is " + (PaymentStatus)request.PaymentStatus);

							}
						}
					}
					else
					{
						 
						ifExists.VerifiedAdminStatus = (AdminpaymentStatus)request.AdminpaymentStatus;
						_db.Accounts.Update(ifExists);
						await _db.SaveChangesAsync();

						 

					}


					




					return await Task.FromResult(new AccountsResponse
					{
						IsOk = true,
						Response = $"Accounts record updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new AccountsResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Accounts.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateAccounts
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<AccountsResponse> StatusUpdateAccounts(AccountsRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).Include(i => i.User).FirstOrDefaultAsync();
				SendNotification notification = new SendNotification();
				if (ifExists != null)
				{


					 
					if ((Bill)ifExists.BillFor == Bill.Maintenance)
					{

						ifExists.PaymentStatus = PaymentStatus.Paid;
					}
					if ((Bill)ifExists.BillFor == Bill.Renovation || (Bill)ifExists.BillFor == Bill.MoveOut || (Bill)ifExists.BillFor == Bill.MoveIn )
					{

						ifExists.PaymentStatus = PaymentStatus.Refunded;
					}
					if ((Bill)ifExists.BillFor == Bill.FacilityDepositFees)
					{

						ifExists.PaymentStatus = PaymentStatus.Refunded;
					}
					if ((Bill)ifExists.BillFor == Bill.FacilityUsageFees)
					{

						ifExists.PaymentStatus = PaymentStatus.Paid;
					}
					if ((Bill)ifExists.BillFor == Bill.Panality)
					{

						ifExists.PaymentStatus = PaymentStatus.Paid;
					}
					ifExists.IsClose = true;
					ifExists.DateModified = DateTime.Now;

					_db.Accounts.Update(ifExists);
					await _db.SaveChangesAsync();

					//Send Notification

					var ifExistss = await _db.Units.Where(x => x.UnitId == Guid.Parse(request.UnitId)).Include(u => u.User).FirstOrDefaultAsync();

					if (ifExistss != null)
					{
						OwnerTenantIfo unitRequest = new();

						//Owner Info

						var owner = await _db.Users.Where(i => i.UserId == ifExistss.User!.UserId).FirstOrDefaultAsync();

						if (owner != null)
						{
							var user = await _db.Users.Where(i => i.UserId == owner.UserId).FirstOrDefaultAsync();

							_ = notification.HitNotification(user!.DeviceToken!, "Accounts Status", "Your Accounts Status is " + (PaymentStatus)request.PaymentStatus);
						}


						//Tentend
						var Tenant = await _db.Users.Where(i => i.UserId == ifExistss!.Tenant!).FirstOrDefaultAsync();

						if (Tenant != null)
						{
							var user = await _db.Users.Where(i => i.UserId == Tenant.UserId).FirstOrDefaultAsync();

							_ = notification.HitNotification(user!.DeviceToken!, "Accounts Status", "Your Accounts Status is " + (PaymentStatus)request.PaymentStatus);

						}
					}

						


					return await Task.FromResult(new AccountsResponse
					{
						IsOk = true,
						Response = $"Accounts record updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new AccountsResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Accounts.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateAccounts
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<AccountsResponse> UpdateAccounts(AccountsRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).FirstOrDefaultAsync();
				SendNotification notification = new SendNotification();
				if (ifExists != null)
				{

					if (request.FeeTitle != null)
						ifExists.FeeTitle = request.FeeTitle;
					else ifExists.FeeTitle = ifExists.FeeTitle;

					if (request.Fees != 0.0)
						ifExists.Fees = request.Fees;
					else ifExists.Fees = ifExists.Fees;

					if (request.Description != null)
						ifExists.Description = request.Description;
					else ifExists.Description = ifExists.Description;

					if ((PaymentStatus)request.PaymentStatus != PaymentStatus.Nill)
						ifExists.PaymentStatus = (PaymentStatus)request.PaymentStatus;
					else ifExists.PaymentStatus = ifExists.PaymentStatus;
                    if ((Bill)request.PaymentFor != Bill.BillNill)
                        ifExists.BillFor = (Bill)request.PaymentFor;
                    else ifExists.BillFor = ifExists.BillFor;

                    ifExists.DateModified = DateTime.Now;

					_db.Accounts.Update(ifExists);
					await _db.SaveChangesAsync();

					//Send Notification

					var user = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

					_ = notification.HitNotification(user!.DeviceToken!, "Accounts Status", "Your Accounts Status is " + (PaymentStatus)request.PaymentStatus);


					return await Task.FromResult(new AccountsResponse
					{
						IsOk = true,
						Response = $"Accounts record updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new AccountsResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Accounts.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetAccountsById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AccountsRequest> GetAccountsById(AccountsLookupModel request, ServerCallContext context)
		{
			try
			{
				AccountsRequest accountsRequest = new();
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).Include(u => u.User).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					accountsRequest.AccountsId = ifExists.AccountsId.ToString();
					accountsRequest.ResidenceId = ifExists.Residence?.ResidenceId.ToString();
					accountsRequest.FeeTitle = ifExists.FeeTitle;
					accountsRequest.Fees = ifExists.Fees;
					accountsRequest.Description = ifExists.Description;
					accountsRequest.PaymentStatus = (PaymentStatusModel)ifExists.PaymentStatus;
					accountsRequest.PaymentFor = (BillModel)ifExists.BillFor;
					accountsRequest.User = new UserRequest()
					{
						UserId = ifExists.User?.UserId.ToString(),
						FirstName = ifExists.User?.FirstName,
						LastName = ifExists.User?.LastName,
						Email = ifExists.User?.Email,
						NRIC = ifExists.User?.NRIC,
						Passport = ifExists.User?.Passport,
					};

					return await Task.FromResult(accountsRequest);
				}
				else
				{
					accountsRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(accountsRequest);
				}
			}
			catch (Exception ex)
			{
				AccountsRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetUserUnitAccountsById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<UnitAccountsResponse> GetUserUnitAccountsById(UnitAccountsRequest request, ServerCallContext context)
		{
			try
			{
				UnitAccountsResponse accountsRequest = new();
				var userifExists = await _db.Users.Where(x => x.UserId == Guid.Parse(request.UnitId)).FirstOrDefaultAsync();

				if (userifExists != null)
				{
				var ifExists = await _db.Units.Where(x => x.User!.UserId ==   userifExists.UserId).Include(u => u.User).FirstOrDefaultAsync();
                    if (ifExists != null)
                    {
						OwnerTenantIfo unitRequest = new();

						//Owner Info

						var owner = await _db.Users.Where(i => i.UserId == ifExists!.User!.UserId).FirstOrDefaultAsync();

						if (owner != null)
						{
							UserRequest ownerinfo = new UserRequest();
							ownerinfo.FirstName = owner.FirstName;
							ownerinfo.LastName = owner.LastName;
							ownerinfo.PhoneNumber = owner.PhoneNumber;
							ownerinfo.NRIC = owner.NRIC;
							unitRequest.Owner = ownerinfo;
						}


						//Tentend
						var Tenant = await _db.Users.Where(i => i.UserId == ifExists!.Tenant!).FirstOrDefaultAsync();

						if (Tenant != null)
						{
							UserRequest Tenantinfo = new UserRequest();
							Tenantinfo.FirstName = Tenant.FirstName;
							Tenantinfo.LastName = Tenant.LastName;
							Tenantinfo.PhoneNumber = Tenant.PhoneNumber;
							Tenantinfo.NRIC = Tenant.NRIC;
							unitRequest.Owner = Tenantinfo;

						}


						UnitRequest unit = new();
						unit.UnitId = ifExists.UnitId.ToString();
						unit.UnitPrefix = ifExists.UnitPrefix;
						unit.UnitFloorNumber = ifExists.UnitFloorNumber;
						unit.UnitNumber = ifExists.UnitNumber;
						unit.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
						unit.Description = ifExists.Description;
						unit.IsPrimary = ifExists.IsPrimary;
						unit.UnitRole = (UnitRoleModel)ifExists.UnitRole;
						unit.UnitFurnishType = (UnitFurnishTypeModel)ifExists.UnitFurnishType;
						unit.UnitType = (UnitTypeModel)ifExists.UnitType;
						unit.LeaseFrom = ifExists.LeaseFrom.ToString();
						unit.LeaseTo = ifExists.LeaseTo.ToString();
						unit.UnitPrice = ifExists.UnitPrice;
						unit.NumberOfBedRoom = ifExists.NumberOfBedRoom;
						unit.NumberOfBathroom = ifExists.NumberOfBathroom;
						unit.Description = ifExists.Description;
						unit.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
						unit.UnitSoldDate = ifExists.UnitSoldDate.ToString();
						accountsRequest.UnitIfo = unit;
						accountsRequest.OwnerTenantIfo = unitRequest;


						var accounts = await _db.Accounts.Where(i => i.Unit!.UnitId == ifExists.UnitId).ToListAsync();

						if (accounts != null)
						{
							accountsRequest.MaintainPending = accounts.Where(i => i.BillFor == Bill.Maintenance && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.Maintenance && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";
							accountsRequest.RenovationDeposite = accounts.Where(i => (i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && i.PaymentStatus == PaymentStatus.Deposit).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => (i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && (i.PaymentStatus == PaymentStatus.Deposit)).Sum(i => i.Fees).ToString() : "0";
							accountsRequest.Renovationrefund = accounts.Where(i => (i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && (i.PaymentStatus == PaymentStatus.Refunded)).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => (i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && (i.PaymentStatus == PaymentStatus.Refunded)).Sum(i => i.Fees).ToString() : "0";
							accountsRequest.PenantyPending = accounts.Where(i => i.BillFor == Bill.Panality && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.Panality && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";
							accountsRequest.FacilitiesDeposite = accounts.Where(i => i.BillFor == Bill.FacilityDepositFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.FacilityDepositFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";
							accountsRequest.FacilitiesUsagePending = accounts.Where(i => i.BillFor == Bill.FacilityUsageFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.FacilityUsageFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";

							var MaintainItems = accounts.Where(i => i.BillFor == Bill.Maintenance).ToList();
							if (MaintainItems != null)
							{
								List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

								foreach (var item in MaintainItems)
								{
									AccountsRequest accountsRequestdata = new AccountsRequest();
									accountsRequestdata.AccountsId = item.AccountsId.ToString();
									accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
									accountsRequestdata.FeeTitle = item.FeeTitle;
									accountsRequestdata.Fees = item.Fees;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.DateCreated = item.DateCreated.ToString();
									accountsRequestdata.SendDate = item.SendDate;
									accountsRequestdata.Repeat = item.Repeat;
									accountsRequestdata.IsClose = item.IsClose;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
									accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
									if (item.PaymentProof != null)
									{
										accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

									}
									accountsRequests.Add(accountsRequestdata);

								}
								accountsRequest.MaintainItems.Add(accountsRequests);

							}
							var RenovationItems = accounts.Where(i => i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut).ToList();
							if (RenovationItems != null)
							{
								List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

								foreach (var item in RenovationItems)
								{
									AccountsRequest accountsRequestdata = new AccountsRequest();
									accountsRequestdata.AccountsId = item.AccountsId.ToString();
									accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
									accountsRequestdata.FeeTitle = item.FeeTitle;
									accountsRequestdata.Fees = item.Fees;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.DateCreated = item.DateCreated.ToString();
									accountsRequestdata.SendDate = item.SendDate;
									accountsRequestdata.Repeat = item.Repeat;
									accountsRequestdata.IsClose = item.IsClose;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
									accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
									if (item.PaymentProof != null)
									{
										accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

									}
									accountsRequests.Add(accountsRequestdata);

								}
								accountsRequest.RenovationItems.Add(accountsRequests);

							}
							var PenantyItems = accounts.Where(i => i.BillFor == Bill.Panality).ToList();
							if (PenantyItems != null)
							{
								List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

								foreach (var item in PenantyItems)
								{
									AccountsRequest accountsRequestdata = new AccountsRequest();
									accountsRequestdata.AccountsId = item.AccountsId.ToString();
									accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
									accountsRequestdata.FeeTitle = item.FeeTitle;
									accountsRequestdata.Fees = item.Fees;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.DateCreated = item.DateCreated.ToString();
									accountsRequestdata.SendDate = item.SendDate;
									accountsRequestdata.Repeat = item.Repeat;
									accountsRequestdata.IsClose = item.IsClose;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
									accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
									if (item.PaymentProof != null)
									{
										accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

									}
									accountsRequests.Add(accountsRequestdata);

								}
								accountsRequest.PenantyItems.Add(accountsRequests);

							}
							var FacilitiesItems = accounts.Where(i => i.BillFor == Bill.FacilityDepositFees || i.BillFor == Bill.FacilityUsageFees).ToList();
							if (FacilitiesItems != null)
							{
								List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

								foreach (var item in FacilitiesItems)
								{
									AccountsRequest accountsRequestdata = new AccountsRequest();
									accountsRequestdata.AccountsId = item.AccountsId.ToString();
									accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
									accountsRequestdata.FeeTitle = item.FeeTitle;
									accountsRequestdata.Fees = item.Fees;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.DateCreated = item.DateCreated.ToString();
									accountsRequestdata.SendDate = item.SendDate != null ? item.SendDate : "0";
									accountsRequestdata.Repeat = item.Repeat != null ? item.SendDate : "0";
									accountsRequestdata.IsClose = item.IsClose;
									accountsRequestdata.Description = item.Description;
									accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
									accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
									if (item.PaymentProof != null)
									{
										accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

									}
									accountsRequests.Add(accountsRequestdata);

								}
								accountsRequest.FacilitiesItems.Add(accountsRequests);

							}

						}

					}





					return await Task.FromResult(accountsRequest);
				}
				else
				{
					accountsRequest.Error = new()
					{
						Message = "No record found",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(accountsRequest);
				}
			}
			catch (Exception ex)
			{
				UnitAccountsResponse model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetUnitAccountsById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<UnitAccountsResponse> GetUnitAccountsById(UnitAccountsRequest request, ServerCallContext context)
		{
			try
			{
				UnitAccountsResponse accountsRequest = new();
				var ifExists = await _db.Units.Where(x => x.UnitId == Guid.Parse(request.UnitId) ).Include(u => u.User).Include(b => b.Building).FirstOrDefaultAsync();

			


                if (ifExists != null)
				{
					OwnerTenantIfo unitRequest = new();
					 
						//Owner Info

						var owner = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

						if (owner != null)
						{
							UserRequest ownerinfo = new UserRequest();
							ownerinfo.FirstName = owner.FirstName;
							ownerinfo.LastName = owner.LastName;
							ownerinfo.PhoneNumber = owner.PhoneNumber;
							ownerinfo.NRIC = owner.NRIC;
							unitRequest.Owner = ownerinfo;
						}


						//Tentend
						var Tenant = await _db.Users.Where(i => i.UserId == ifExists!.Tenant!).FirstOrDefaultAsync();

						if (Tenant != null)
						{
							UserRequest Tenantinfo = new UserRequest();
							Tenantinfo.FirstName = Tenant.FirstName;
							Tenantinfo.LastName = Tenant.LastName;
							Tenantinfo.PhoneNumber = Tenant.PhoneNumber;
							Tenantinfo.NRIC = Tenant.NRIC;
							unitRequest.Owner = Tenantinfo;

						}


					UnitRequest unit = new();
					unit.UnitId = ifExists.UnitId.ToString();
					unit.UnitPrefix = ifExists.UnitPrefix;
					unit.UnitFloorNumber = ifExists.UnitFloorNumber;
					unit.UnitNumber = ifExists.UnitNumber;
					unit.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
					unit.Description = ifExists.Description;
					unit.IsPrimary = ifExists.IsPrimary;
					unit.UnitRole = (UnitRoleModel)ifExists.UnitRole;
					unit.UnitFurnishType = (UnitFurnishTypeModel)ifExists.UnitFurnishType;
					unit.UnitType = (UnitTypeModel)ifExists.UnitType;
					unit.LeaseFrom = ifExists.LeaseFrom.ToString();
					unit.LeaseTo = ifExists.LeaseTo.ToString();
					unit.UnitPrice = ifExists.UnitPrice;
					unit.NumberOfBedRoom = ifExists.NumberOfBedRoom;
					unit.NumberOfBathroom = ifExists.NumberOfBathroom;
					unit.Description = ifExists.Description;
					unit.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
					unit.UnitSoldDate = ifExists.UnitSoldDate.ToString();
					accountsRequest.UnitIfo = unit;
					accountsRequest.OwnerTenantIfo = unitRequest;


					var accounts = await _db.Accounts.Where(i => i.Unit!.UnitId == ifExists.UnitId).ToListAsync();

                    if (accounts != null)
                    {
						accountsRequest.MaintainPending = accounts.Where(i => i.BillFor == Bill.Maintenance && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() !=  null ? accounts.Where(i => i.BillFor == Bill.Maintenance && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() :"0";
						accountsRequest.RenovationDeposite = accounts.Where(i =>(i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && i.PaymentStatus == PaymentStatus.Deposit).Sum(i => i.Fees).ToString() != null ? accounts.Where(i =>( i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) && (i.PaymentStatus == PaymentStatus.Deposit)).Sum(i => i.Fees).ToString() : "0";
						accountsRequest.Renovationrefund = accounts.Where(i => (i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut) &&( i.PaymentStatus == PaymentStatus.Refunded)).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => ( i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut )&& (i.PaymentStatus == PaymentStatus.Refunded)).Sum(i => i.Fees).ToString() : "0";
						accountsRequest.PenantyPending = accounts.Where(i => i.BillFor == Bill.Panality && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.Panality && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";
						accountsRequest.FacilitiesDeposite = accounts.Where(i => i.BillFor == Bill.FacilityDepositFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.FacilityDepositFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";
						accountsRequest.FacilitiesUsagePending = accounts.Where(i => i.BillFor == Bill.FacilityUsageFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() != null ? accounts.Where(i => i.BillFor == Bill.FacilityUsageFees && i.PaymentStatus == PaymentStatus.NotPaid).Sum(i => i.Fees).ToString() : "0";

						var MaintainItems = accounts.Where(i => i.BillFor == Bill.Maintenance).ToList();
                        if (MaintainItems != null)
                        {
							List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

                            foreach (var item in MaintainItems)
                            {
								AccountsRequest accountsRequestdata = new AccountsRequest();
								accountsRequestdata.AccountsId = item.AccountsId.ToString();
								accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
								accountsRequestdata.FeeTitle = item.FeeTitle;
								accountsRequestdata.Fees = item.Fees;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.DateCreated = item.DateCreated.ToString();
								accountsRequestdata.SendDate = item.SendDate;
								accountsRequestdata.Repeat = item.Repeat;
								accountsRequestdata.IsClose = item.IsClose;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
								accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
								if (item.PaymentProof != null)
								{
									accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

								}
								accountsRequests.Add(accountsRequestdata);

							}
							accountsRequest.MaintainItems.Add(accountsRequests);

						}
						var RenovationItems = accounts.Where(i => i.BillFor == Bill.Renovation || i.BillFor == Bill.MoveIn || i.BillFor == Bill.MoveOut).ToList();
						if (RenovationItems != null)
						{
							List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

							foreach (var item in RenovationItems)
							{
								AccountsRequest accountsRequestdata = new AccountsRequest();
								accountsRequestdata.AccountsId = item.AccountsId.ToString();
								accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
								accountsRequestdata.FeeTitle = item.FeeTitle;
								accountsRequestdata.Fees = item.Fees;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.DateCreated = item.DateCreated.ToString();
								accountsRequestdata.SendDate = item.SendDate;
								accountsRequestdata.Repeat = item.Repeat;
								accountsRequestdata.IsClose = item.IsClose;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
								accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
                                if (item.PaymentProof != null)
                                {
                                accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof); 
                                    
                                }
								accountsRequests.Add(accountsRequestdata);

							}
							accountsRequest.RenovationItems.Add(accountsRequests);

						}
						var PenantyItems = accounts.Where(i => i.BillFor == Bill.Panality).ToList();
						if (PenantyItems != null)
						{
							List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

							foreach (var item in PenantyItems)
							{
								AccountsRequest accountsRequestdata = new AccountsRequest();
								accountsRequestdata.AccountsId = item.AccountsId.ToString();
								accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
								accountsRequestdata.FeeTitle = item.FeeTitle;
								accountsRequestdata.Fees = item.Fees;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.DateCreated = item.DateCreated.ToString();
								accountsRequestdata.SendDate = item.SendDate;
								accountsRequestdata.Repeat = item.Repeat;
								accountsRequestdata.IsClose = item.IsClose;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
								accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
								if (item.PaymentProof != null)
								{
									accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

								}
								accountsRequests.Add(accountsRequestdata);

							}
							accountsRequest.PenantyItems.Add(accountsRequests);

						}
						var FacilitiesItems = accounts.Where(i => i.BillFor == Bill.FacilityDepositFees || i.BillFor == Bill.FacilityUsageFees).ToList();
						if (FacilitiesItems != null)
						{
							List<AccountsRequest> accountsRequests = new List<AccountsRequest>();

							foreach (var item in FacilitiesItems)
							{
								AccountsRequest accountsRequestdata = new AccountsRequest();
								accountsRequestdata.AccountsId = item.AccountsId.ToString();
								accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
								accountsRequestdata.FeeTitle = item.FeeTitle;
								accountsRequestdata.Fees = item.Fees;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.DateCreated = item.DateCreated.ToString();
								accountsRequestdata.SendDate = item.SendDate != null ? item.SendDate : "0";
								accountsRequestdata.Repeat = item.Repeat != null ? item.SendDate : "0";
								accountsRequestdata.IsClose = item.IsClose;
								accountsRequestdata.Description = item.Description;
								accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
								accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
								if (item.PaymentProof != null)
								{
									accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

								}
								accountsRequests.Add(accountsRequestdata);

							}
							accountsRequest.FacilitiesItems.Add(accountsRequests);

						}

					}



					 

					return await Task.FromResult(accountsRequest);
				}
				else
				{
					accountsRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(accountsRequest);
				}
			}
			catch (Exception ex)
			{
				UnitAccountsResponse model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion
		#region GetAllAccountss
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AccountsList> GetAllAccounts(ResidenceAccountsLookupModel request, ServerCallContext context)
		{
			AccountsList obj = new AccountsList();
			DateTime FromDate = DateTime.Parse(request.DateCreated);
			DateTime ToDate = DateTime.Parse(request.DateModified);
			try
			{
				List<AccountsRequest> accountsList = new List<AccountsRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var ifExists = await _db.Accounts.Where(x => x.DateCreated.Date >= FromDate.Date && x.DateCreated.Date <= ToDate.Date && x.Residence == residence && x.PaymentStatus ==(PaymentStatus) request.PaymentStatus && x.BillFor == (Bill)request.PaymentFor).ToListAsync();

				if (request.PaymentStatus == PaymentStatusModel.Nill && request.PaymentFor == BillModel.BillNill)
				{
					 ifExists = await _db.Accounts.Where(x => x.Residence == residence).ToListAsync();

				}
				if (ifExists.Count != 0)
				{
					foreach (var item in ifExists)
					{
						var unit = await _db.Units.Where(i => i.UnitId == item.Unit!.UnitId).FirstOrDefaultAsync();
						AccountsRequest accountsRequest = new AccountsRequest()
						{
							AccountsId = item.AccountsId.ToString(),
							ResidenceId = item.Residence?.ResidenceId.ToString(),							 
							FeeTitle = item.FeeTitle,
							Repeat = unit!.UnitPrefix + "-" + unit!.UnitFloorNumber + "-" + unit!.UnitNumber,
							Fees = item.Fees,
							Description = item.Description,
							PaymentStatus = (PaymentStatusModel)item.PaymentStatus,
                            PaymentFor = (BillModel)item.BillFor,
                            DateCreated = item.DateCreated.ToString(),
							DateModified = item.DateModified.ToString()
						};

						accountsList.Add(accountsRequest);
					}
					obj.Items.AddRange(accountsList);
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

		#region GetAllAccountss
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AccountsList> GetUnitAllAccounts(ResidenceAccountsLookupModel request, ServerCallContext context)
		{
			AccountsList obj = new AccountsList();
			try
			{
				List<AccountsRequest> accountsList = new List<AccountsRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var ifExists = await _db.Accounts.Where(x => x.Residence == residence && x.VerifiedAdminStatus == AdminpaymentStatus.PaymentRequested).Include(i => i.Unit).ToListAsync();

				if (ifExists.Count != 0)
				{
					foreach (var item in ifExists)
					{
						var unit = await _db.Units.Where(i => i.UnitId == item.Unit!.UnitId).FirstOrDefaultAsync();

						AccountsRequest accountsRequestdata = new AccountsRequest();
						accountsRequestdata.AccountsId = item.AccountsId.ToString();
						accountsRequestdata.ResidenceId = item.Residence?.ResidenceId.ToString();
						accountsRequestdata.FeeTitle = item.FeeTitle;
						accountsRequestdata.Fees = item.Fees;
						accountsRequestdata.Description = item.Description;
						accountsRequestdata.DateCreated = item.DateCreated.ToString();
						accountsRequestdata.SendDate = item.SendDate;
						accountsRequestdata.Repeat = unit!.UnitPrefix+"-"+ unit!.UnitFloorNumber +"-"+ unit!.UnitNumber;
						accountsRequestdata.IsClose = item.IsClose;
						accountsRequestdata.Description = item.Description;
						accountsRequestdata.PaymentStatus = (PaymentStatusModel)item.PaymentStatus;
						accountsRequestdata.PaymentFor = (BillModel)item.BillFor;
						if (item.PaymentProof != null)
						{
							accountsRequestdata.PaymentProof = ByteString.CopyFrom(item.PaymentProof);

						}
					 

						accountsList.Add(accountsRequestdata);
					}
					obj.Items.AddRange(accountsList);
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

		#region GetAllAccountsMaintanence
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<AccountsList> GetAllAccountsMaintanence(ResidenceAccountsLookupModel request, ServerCallContext context)
        {
            AccountsList obj = new AccountsList();
            try
            {
                List<AccountsRequest> accountsList = new List<AccountsRequest>();

                var residence = new Residence();
                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }

                var ifExists = await _db.Accounts.Where(x => x.Residence == residence && x.PaymentStatus == PaymentStatus.NotPaid && x.User!.UserId == Guid.Parse(request.User) &&( x.BillFor == Bill.Maintenance || x.BillFor == Bill.FacilityDepositFees || x.BillFor == Bill.FacilityUsageFees || x.BillFor == Bill.Panality) ).ToListAsync();

                if (ifExists.Count != 0)
                {
                    foreach (var item in ifExists)
                    {
                        AccountsRequest accountsRequest = new AccountsRequest()
                        {
                            AccountsId = item.AccountsId.ToString(),
                            ResidenceId = item.Residence?.ResidenceId.ToString(),
                            User = new UserRequest()
                            {
                                UserId = item.User?.UserId.ToString(),
                                FirstName = item.User?.FirstName,
                                LastName = item.User?.LastName,
                                Email = item.User?.Email,
                                NRIC = item.User?.NRIC,
                                Passport = item.User?.Passport,
                            },
                            FeeTitle = item.FeeTitle,
                            Fees = item.Fees,
                            Description = item.Description,
                            PaymentStatus = (PaymentStatusModel)item.PaymentStatus,
                            PaymentFor = (BillModel)item.BillFor,
                            DateCreated = item.DateCreated.ToString(),
                            DateModified = item.DateModified.ToString()
                        };

                        accountsList.Add(accountsRequest);
                    }
                    obj.Items.AddRange(accountsList);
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

        #region GetAllAccountsRenovation
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<AccountsList> GetAllAccountsRenovation(ResidenceAccountsLookupModel request, ServerCallContext context)
        {
            AccountsList obj = new AccountsList();
            try
            {
                List<AccountsRequest> accountsList = new List<AccountsRequest>();

                var residence = new Residence();
                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }

                var ifExists = await _db.Accounts.Where(x => x.Residence == residence && x.BillFor == Bill.Renovation && x.PaymentStatus == PaymentStatus.Paid && x.User.UserId == Guid.Parse(request.User)).ToListAsync();

                if (ifExists.Count != 0)
                {
                    foreach (var item in ifExists)
                    {
                        AccountsRequest accountsRequest = new AccountsRequest()
                        {
                            AccountsId = item.AccountsId.ToString(),
                            ResidenceId = item.Residence?.ResidenceId.ToString(),
                            User = new UserRequest()
                            {
                                UserId = item.User?.UserId.ToString(),
                                FirstName = item.User?.FirstName,
                                LastName = item.User?.LastName,
                                Email = item.User?.Email,
                                NRIC = item.User?.NRIC,
                                Passport = item.User?.Passport,
                            },
                            FeeTitle = item.FeeTitle,
                            Fees = item.Fees,
                            Description = item.Description,
                            PaymentStatus = (PaymentStatusModel)item.PaymentStatus,
                            PaymentFor = (BillModel)item.BillFor,
                            DateCreated = item.DateCreated.ToString(),
                            DateModified = item.DateModified.ToString()
                        };

                        accountsList.Add(accountsRequest);
                    }
                    obj.Items.AddRange(accountsList);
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

        #region GetAllAccountsReport
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<AccountsList> GetAllAccountsReport(ResidenceAccountsLookupModel request, ServerCallContext context)
        {
            AccountsList obj = new AccountsList();
            try
            {
                List<AccountsRequest> accountsList = new List<AccountsRequest>();

                var residence = new Residence();
                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }

                var ifExists = await _db.Accounts.Where(x => x.Residence == residence && x.User.UserId == Guid.Parse(request.User) && (x.BillFor == Bill.Maintenance && x.PaymentStatus == PaymentStatus.Paid) || (x.BillFor == Bill.Renovation &&  x.PaymentStatus == PaymentStatus.Refunded)).ToListAsync();

                if (ifExists.Count != 0)
                {
                    foreach (var item in ifExists)
                    {
                        AccountsRequest accountsRequest = new AccountsRequest()
                        {
                            AccountsId = item.AccountsId.ToString(),
                            ResidenceId = item.Residence?.ResidenceId.ToString(),
                            User = new UserRequest()
                            {
                                UserId = item.User?.UserId.ToString(),
                                FirstName = item.User?.FirstName,
                                LastName = item.User?.LastName,
                                Email = item.User?.Email,
                                NRIC = item.User?.NRIC,
                                Passport = item.User?.Passport,
                            },
                            FeeTitle = item.FeeTitle,
                            Fees = item.Fees,
                            Description = item.Description,
                            PaymentStatus = (PaymentStatusModel)item.PaymentStatus,
                            PaymentFor = (BillModel)item.BillFor,
                            DateCreated = item.DateCreated.ToString(),
                            DateModified = item.DateModified.ToString()
                        };

                        accountsList.Add(accountsRequest);
                    }
                    obj.Items.AddRange(accountsList);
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

        #region DeleteAccounts
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AccountsResponse> DeleteAccounts(AccountsLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Accounts.Where(x => x.AccountsId == Guid.Parse(request.AccountsId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new AccountsResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				_db.Accounts.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new AccountsResponse
				{
					IsOk = true,
					Response = $"Accounts record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AccountsResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
