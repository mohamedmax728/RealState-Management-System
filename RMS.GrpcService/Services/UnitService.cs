using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Net;
using UnitStatus = RMS.Utility.Models.UnitStatus;

namespace RMS.GrpcService.Services
{
	public class UnitService : RpcUnit.RpcUnitBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public UnitService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertUnit
		[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,User,ManagementAdmin")]
		public override async Task<UnitResponse> InsertUnit(UnitRequestList request, ServerCallContext context)
		{
			try
			{
				if (request.Items.Count != 0 && request.BuildingId != null)
				{
					var building = await _db.Buildings.FindAsync(Guid.Parse(request.BuildingId));

					foreach (var item in request.Items)
					{
						#region Unit Stuff

						Unit Unit = new Unit()
						{
							UnitId = Guid.NewGuid(),
							UnitPrefix = item.UnitPrefix,
							UnitFloorNumber = item.UnitFloorNumber,
							UnitNumber = item.UnitNumber,
							UnitStatus = (UnitStatus)item.UnitStatus,
							Building = building,
							DateCreated = DateTime.Now
						};

						_db.Units.Add(Unit);
						await _db.SaveChangesAsync();

						#endregion
					}

					#region Building Stuff
					if (building != null)
					{
						building.IsUnitCreated = true;

						_db.Buildings.Update(building);
						await _db.SaveChangesAsync();
					}
					#endregion

					return await Task.FromResult(new UnitResponse
					{
						IsOk = true,
						Response = $"Units created successfully."
					});
				}
				else
				{
					return await Task.FromResult(new UnitResponse
					{
						IsOk = false,
						Error = new() { Message = $"Empty List.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateUnit
		//[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,User")]
		public override async Task<UnitResponse> UpdateUnit(UnitRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Units.Where(x => x.UnitId == Guid.Parse(request.UnitId)).FirstOrDefaultAsync();

				var building = new Building();
				var user = new User();
				if (request.BuildingId != null && request.UserId != null)
				{
					building = await _db.Buildings.FindAsync(Guid.Parse(request.BuildingId));
					user = await _db.Users.FindAsync(Guid.Parse(request.UserId));
				}

				if (ifExists != null)
				{
					//Role Request

					if (UnitRole.Tenant == (UnitRole)request.UnitRole)
					{
						ifExists.Tenant = Guid.Parse(request.UserId!);
						ifExists.UnitTenantRole = (UnitRole)request.UnitRole;
						ifExists.TenantActive = false;
						ifExists.DateModified = DateTime.Now;

					}
					else
					{
						if (request.UnitRole != 0)
							ifExists.UnitRole = (UnitRole)request.UnitRole;

						if (request.UnitNumber != null)
							ifExists.UnitNumber = request.UnitNumber;

						ifExists.IsPrimary = request.IsPrimary;

						if (request.UnitStatus != 0)
							ifExists.UnitStatus = (UnitStatus)request.UnitStatus;



						if (request.UnitFurnishType != 0)
							ifExists.UnitFurnishType = (UnitFurnishType)request.UnitFurnishType;

						if (request.UnitType != 0)
							ifExists.UnitType = (UnitType)request.UnitType;

						if (request.LeaseFrom != null)
							ifExists.LeaseFrom = DateTime.Now;

						if (request.LeaseTo != null)
							ifExists.LeaseTo = DateTime.Now;

						if (request.UnitPrice != 0)
							ifExists.UnitPrice = request.UnitPrice;

						if (request.NumberOfBathroom != 0)
							ifExists.NumberOfBathroom = request.NumberOfBathroom;

						if (request.NumberOfBedRoom != 0)
							ifExists.NumberOfBedRoom = request.NumberOfBedRoom;

					 

						if (request.UnitSoldDate != null)
							ifExists.UnitSoldDate = DateTime.Now;

						if (building != null)
							ifExists.Building = building;

						if (user != null)
							ifExists.User = user;

						ifExists.DateModified = DateTime.Now;

                        if (request.Description  != null)
                        {
							var parking = await _db.UnitParkings.Where(i => i.UnitParkingId == Guid.Parse(request.Description)).FirstOrDefaultAsync();
                            if (parking != null)
                            {
								parking.UnitId = ifExists.UnitId;
								_db.UnitParkings.Update(parking);
								await _db.SaveChangesAsync();

							}


                        }
					}




					

					_db.Units.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new UnitResponse
					{
						IsOk = true,
						Response = $"Unit updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new UnitResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Unit profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion


		#region UnitListById
		public override async Task<UnitsList> GetSoldUnitList(ResidentUnitListLookupModel request, ServerCallContext context)
		{
			UnitsList obj = new UnitsList();
			try
			{				 

				var units = await _db.Units.Where(x => x.UnitStatus == UnitStatus.Sold && x.Building!.Residence!.ResidenceId == Guid.Parse(request.ResidentId)).Include(b => b.Building).Include(u => u.User).ToListAsync();

				if (units.Count != 0)
				{
					foreach (var unit in units)
					{
						var MaintainPending = "0";
						var PenantyPending = "0";
						var FacilitiesUsagePending = "0";
						var MaintainPaid = "0";
						var PenantyPaid = "0";
						var FacilitiesUsagePaid = "0";

						//Account

						var maintainPendingamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId && i.PaymentStatus == PaymentStatus.NotPaid && i.BillFor == RMS.Utility.Models.Enum.Bill.Maintenance).ToListAsync();
                        if (maintainPendingamount != null)
                        {
							MaintainPending = maintainPendingamount.Sum(i => i.Fees).ToString();

						}
						var PenantyPendingamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId && i.PaymentStatus == PaymentStatus.NotPaid && i.BillFor == RMS.Utility.Models.Enum.Bill.Panality).ToListAsync();
						if (PenantyPendingamount != null)
						{
							PenantyPending = PenantyPendingamount.Sum(i => i.Fees).ToString();

						}
						var FacilitiesUsagePendingamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId && i.PaymentStatus == PaymentStatus.NotPaid && i.BillFor == RMS.Utility.Models.Enum.Bill.FacilityUsageFees).ToListAsync();
						if (FacilitiesUsagePending != null)
						{
							FacilitiesUsagePending = FacilitiesUsagePendingamount.Sum(i => i.Fees).ToString();

						}


						var maintainPaidamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId  && i.BillFor == RMS.Utility.Models.Enum.Bill.Maintenance).ToListAsync();
						if (maintainPaidamount != null)
						{
							MaintainPaid = maintainPaidamount.Sum(i => i.Fees).ToString();

						}
						var PenantyPaidamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId && i.BillFor == RMS.Utility.Models.Enum.Bill.Panality).ToListAsync();
						if (PenantyPaidamount != null)
						{
							PenantyPaid = PenantyPaidamount.Sum(i => i.Fees).ToString();

						}
						var FacilitiesUsagePaidamount = await _db.Accounts.Where(i => i.Unit!.UnitId == unit.UnitId   && i.BillFor == RMS.Utility.Models.Enum.Bill.FacilityUsageFees).ToListAsync();
						if (FacilitiesUsagePaidamount != null)
						{
							FacilitiesUsagePaid = FacilitiesUsagePaidamount.Sum(i => i.Fees).ToString();

						}

						UnitRequest unitRequest = new UnitRequest()
						{
							UnitId = unit.UnitId.ToString(),
							BuildingId = unit?.Building!.BuildingId.ToString(),
							UnitPrefix = unit!.UnitPrefix,
							UnitFloorNumber = unit.UnitFloorNumber,
							UnitNumber = unit.UnitNumber,
							Description = unit.Description,
							UnitStatus = (UnitStatusModel)unit.UnitStatus,
							UnitRole = (UnitRoleModel)unit.UnitRole,
							MaintainPending = MaintainPending,
							PenantyPending = PenantyPending,
							FacilitiesUsagePending = FacilitiesUsagePending,
							MaintainPaid = MaintainPaid,
							PenantyPaid = PenantyPaid,
							FacilitiesUsagePaid = FacilitiesUsagePaid,
						};



						if (unit.User != null)
						{
							var user = new UserRequest();

							user.UserId = unit.User.UserId.ToString();
							user.FirstName = unit.User.FirstName;
							user.LastName = unit.User.LastName;
							user.NRIC = unit.User.NRIC;
							user.Passport = unit.User.Passport;
							user.PhoneNumber = unit.User.PhoneNumber;
							user.Email = unit.User.Email;
							user.Status = (StatusModel)unit.User.Status;

							if (unit.User.Role != null)
							{
								List<AccountRoleModel> accountRoles = new();
								foreach (var role in unit.User.Role)
								{
									accountRoles.Add((AccountRoleModel)role);
								}
								user.Role.Add(accountRoles);
							}

							unitRequest.User = user;

						}

						obj.Items.Add(unitRequest);
					}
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

		#region UnitListById
		public override async Task<UnitsList> GetSoldUnitListById(UnitListLookupModel request, ServerCallContext context)
		{
			UnitsList obj = new UnitsList();
			try
			{
				var building = new Building();

				if (request.BuildingId != null)
				{
					building = await _db.Buildings.FindAsync(Guid.Parse(request.BuildingId));
				}

				var units = await _db.Units.Where(x => x.Building == building && x.UnitStatus == UnitStatus.Sold).Include(b => b.Building).Include(u => u.User).ToListAsync();

				if (units.Count != 0)
				{
					foreach (var unit in units)
					{
						UnitRequest unitRequest = new UnitRequest()
						{
							UnitId = unit.UnitId.ToString(),
							BuildingId = building?.BuildingId.ToString(),
							UnitPrefix = unit.UnitPrefix,
							UnitFloorNumber = unit.UnitFloorNumber,
							UnitNumber = unit.UnitNumber,
							Description = unit.Description,
							UnitStatus = (UnitStatusModel)unit.UnitStatus,
							UnitRole = (UnitRoleModel)unit.UnitRole,
						};

						if (unit.User != null)
						{
							var user = new UserRequest();

							user.UserId = unit.User.UserId.ToString();
							user.FirstName = unit.User.FirstName;
							user.LastName = unit.User.LastName;
							user.NRIC = unit.User.NRIC;
							user.Passport = unit.User.Passport;
							user.PhoneNumber = unit.User.PhoneNumber;
							user.Email = unit.User.Email;
							user.Status = (StatusModel)unit.User.Status;

							if (unit.User.Role != null)
							{
								List<AccountRoleModel> accountRoles = new();
								foreach (var role in unit.User.Role)
								{
									accountRoles.Add((AccountRoleModel)role);
								}
								user.Role.Add(accountRoles);
							}

							unitRequest.User = user;

						}

						obj.Items.Add(unitRequest);
					}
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

		#region UnitListById
		public override async Task<UnitsList> GetUnitListById(UnitListLookupModel request, ServerCallContext context)
		{
			UnitsList obj = new UnitsList();
			try
			{
				var building = new Building();

				if (request.BuildingId != null)
				{
					building = await _db.Buildings.FindAsync(Guid.Parse(request.BuildingId));
				}

				var units = await _db.Units.Where(x => x.Building == building).Include(b => b.Building).Include(u => u.User).ToListAsync();

				if (units.Count != 0)
				{
					foreach (var unit in units)
					{
						UnitRequest unitRequest = new UnitRequest()
						{
							UnitId = unit.UnitId.ToString(),
							BuildingId = building?.BuildingId.ToString(),
							UnitPrefix = unit.UnitPrefix,
							UnitFloorNumber = unit.UnitFloorNumber,
							UnitNumber = unit.UnitNumber,
							Description = unit.Description,
							UnitStatus = (UnitStatusModel)unit.UnitStatus,
							UnitRole = (UnitRoleModel)unit.UnitRole,
						};

						if (unit.User != null)
						{
							var user = new UserRequest();

							user.UserId = unit.User.UserId.ToString();
							user.FirstName = unit.User.FirstName;
							user.LastName = unit.User.LastName;
							user.NRIC = unit.User.NRIC;
							user.Passport = unit.User.Passport;
							user.PhoneNumber = unit.User.PhoneNumber;
							user.Email = unit.User.Email;
							user.Status = (StatusModel)unit.User.Status;

							if (unit.User.Role != null)
							{
								List<AccountRoleModel> accountRoles = new();
								foreach (var role in unit.User.Role)
								{
									accountRoles.Add((AccountRoleModel)role);
								}
								user.Role.Add(accountRoles);
							}

							unitRequest.User = user;

						}

						obj.Items.Add(unitRequest);
					}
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

		#region UpdateUnit
		//[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,User")]
		public override async Task<UnitResponse> UpdateTenantUnit(UnitRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Units.Where(x => x.Tenant == Guid.Parse(request.UserId)).FirstOrDefaultAsync();

			 

				if (ifExists != null)
				{
					 
				    ifExists.TenantActive = true; 
					ifExists.DateModified = DateTime.Now;

					_db.Units.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new UnitResponse
					{
						IsOk = true,
						Response = $"Tenant Activate successfully."
					});
				}
				else
				{
					return await Task.FromResult(new UnitResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Unit profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion


		#region GetResidentOwnerUnitListById
		public override async Task<UnitsList> GetResidentOwnerUnitListById(ResidentUnitListOwnerLookupModel request, ServerCallContext context)
        {
            UnitsList obj = new UnitsList();
            try
            {
                var buildings = new List<Building>();

                if (request.ResidentId != null)
                {
                    var residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidentId));

                    buildings = await _db.Buildings.Where(x => x.Residence == residence && x.IsUnitCreated == true ).ToListAsync();
                }
                if (buildings.Count != 0)
                {
                    foreach (var building in buildings)
                    {
                        var myunits = await _db.Units.Where(x => x.User!.UserId == Guid.Parse(request.UserId)).Include(u => u.User).ToListAsync();

                        if (myunits != null)
                        {  
								foreach (var unit in myunits)
								{
									if (unit.UnitTenantRole == UnitRole.Tenant && !unit.TenantActive)
									{

									 
									UnitRequest unitRequest = new UnitRequest()
									{
										UnitId = unit.UnitId.ToString(),
										BuildingId = building?.BuildingId.ToString(),
										UnitPrefix = unit.UnitPrefix,
										UnitFloorNumber = unit.UnitFloorNumber,
										UnitNumber = unit.UnitNumber,
										Description = unit.Description,
										UnitStatus = (UnitStatusModel)unit.UnitStatus,
										UnitRole = (UnitRoleModel)unit.UnitRole,
									};

									if (unit.User != null)
									{
										var user = new UserRequest();

										var tendentdata = await _db.Users.Where(i => i.UserId == unit.Tenant).FirstOrDefaultAsync();

										user.UserId = tendentdata.UserId.ToString();
										user.FirstName = tendentdata.FirstName;
										user.LastName = tendentdata.LastName;
										user.NRIC = tendentdata.NRIC;
										user.Passport = tendentdata.Passport;
										user.PhoneNumber = tendentdata.PhoneNumber;
										user.Email = tendentdata.Email;
										user.Status = (StatusModel)tendentdata.Status;

										if (unit.User.Role != null)
										{
											List<AccountRoleModel> accountRoles = new();
											foreach (var role in unit.User.Role)
											{
												accountRoles.Add((AccountRoleModel)role);
											}
											user.Role.Add(accountRoles);
										}

										unitRequest.User = user;

									}

									obj.Items.Add(unitRequest);
								}
                                }

                            

                        }
                        
                    }
                    return await Task.FromResult(obj);
                }

                obj.Error = new()
                {
                    Message = "No record found",
                    Code = Convert.ToInt32(HttpStatusCode.NoContent),
                    IsOk = false
                };
                return await Task.FromResult(obj);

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

        #region GetResidentUnitListById
        public override async Task<UnitsList> GetResidentUnitListById(ResidentUnitListLookupModel request, ServerCallContext context)
		{
			UnitsList obj = new UnitsList();
			try
			{
				var buildings = new List<Building>();

				if (request.ResidentId != null)
				{
					var residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidentId));

					buildings = await _db.Buildings.Where(x => x.Residence == residence && x.IsUnitCreated == true).ToListAsync();
				}
				if (buildings.Count != 0)
				{
					foreach (var building in buildings)
					{
						var units = await _db.Units.Where(x => x.Building == building && x.UnitStatus == UnitStatus.Requested && x.UnitRole == UnitRole.Owner).Include(b => b.Building).Include(u => u.User).ToListAsync();

						if (units.Count != 0)
						{
							foreach (var unit in units)
							{
								UnitRequest unitRequest = new UnitRequest()
								{
									UnitId = unit.UnitId.ToString(),
									BuildingId = building?.BuildingId.ToString(),
									UnitPrefix = unit.UnitPrefix,
									UnitFloorNumber = unit.UnitFloorNumber,
									UnitNumber = unit.UnitNumber,
									Description = unit.Description,
									UnitStatus = (UnitStatusModel)unit.UnitStatus,
									UnitRole = (UnitRoleModel)unit.UnitRole,
								};

								if (unit.User != null)
								{
									var user = new UserRequest();

									user.UserId = unit.User.UserId.ToString();
									user.FirstName = unit.User.FirstName;
									user.LastName = unit.User.LastName;
									user.NRIC = unit.User.NRIC;
									user.Passport = unit.User.Passport;
									user.PhoneNumber = unit.User.PhoneNumber;
									user.Email = unit.User.Email;
									user.Status = (StatusModel)unit.User.Status;

									if (unit.User.Role != null)
									{
										List<AccountRoleModel> accountRoles = new();
										foreach (var role in unit.User.Role)
										{
											accountRoles.Add((AccountRoleModel)role);
										}
										user.Role.Add(accountRoles);
									}

									unitRequest.User = user;

								}

								obj.Items.Add(unitRequest);
							}

						}
					}
					return await Task.FromResult(obj);
				}

				obj.Error = new()
				{
					Message = "No record found",
					Code = Convert.ToInt32(HttpStatusCode.NoContent),
					IsOk = false
				};
				return await Task.FromResult(obj);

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

		#region GetResidentUnitListById
		public override async Task<UnitsList> GetSoldResidentUnitListById(ResidentUnitListLookupModel request, ServerCallContext context)
		{
			UnitsList obj = new UnitsList();
			try
			{
				var buildings = new List<Building>();

				if (request.ResidentId != null)
				{
					var residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidentId));

					buildings = await _db.Buildings.Where(x => x.Residence == residence && x.IsUnitCreated == true).ToListAsync();
				}
				if (buildings.Count != 0)
				{
					foreach (var building in buildings)
					{
						var units = await _db.Units.Where(x => x.Building == building && x.UnitStatus == UnitStatus.Sold).Include(b => b.Building).Include(u => u.User).ToListAsync();

						if (units.Count != 0)
						{
							foreach (var unit in units)
							{
								UnitRequest unitRequest = new UnitRequest()
								{
									UnitId = unit.UnitId.ToString(),
									BuildingId = building?.BuildingId.ToString(),
									UnitPrefix = unit.UnitPrefix,
									UnitFloorNumber = unit.UnitFloorNumber,
									UnitNumber = unit.UnitNumber,
									Description = unit.Description,
									UnitStatus = (UnitStatusModel)unit.UnitStatus,
									UnitRole = (UnitRoleModel)unit.UnitRole,
								};

								if (unit.User != null)
								{
									var user = new UserRequest();

									user.UserId = unit.User.UserId.ToString();
									user.FirstName = unit.User.FirstName;
									user.LastName = unit.User.LastName;
									user.NRIC = unit.User.NRIC;
									user.Passport = unit.User.Passport;
									user.PhoneNumber = unit.User.PhoneNumber;
									user.Email = unit.User.Email;
									user.Status = (StatusModel)unit.User.Status;

									if (unit.User.Role != null)
									{
										List<AccountRoleModel> accountRoles = new();
										foreach (var role in unit.User.Role)
										{
											accountRoles.Add((AccountRoleModel)role);
										}
										user.Role.Add(accountRoles);
									}

									unitRequest.User = user;

								}

								obj.Items.Add(unitRequest);
							}

						}
					}
					return await Task.FromResult(obj);
				}

				obj.Error = new()
				{
					Message = "No record found",
					Code = Convert.ToInt32(HttpStatusCode.NoContent),
					IsOk = false
				};
				return await Task.FromResult(obj);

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

		#region GetUnitById
		[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,ManagementAdmin")]
		public override async Task<UnitRequest> GetUnitById(UnitLookupModel request, ServerCallContext context)
		{
			try
			{
				UnitRequest unitRequest = new();
				var ifExists = await _db.Units.Where(i => i.UnitId == Guid.Parse(request.UnitId)).Include(r => r.UnitDocs).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					unitRequest.UnitId = ifExists.UnitId.ToString();
					unitRequest.UnitPrefix = ifExists.UnitPrefix;
					unitRequest.UnitFloorNumber = ifExists.UnitFloorNumber;
					unitRequest.UnitNumber = ifExists.UnitNumber;
					unitRequest.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
					unitRequest.Description = ifExists.Description;
					unitRequest.IsPrimary = ifExists.IsPrimary;
					unitRequest.UnitRole = (UnitRoleModel)ifExists.UnitRole;
					unitRequest.UnitFurnishType = (UnitFurnishTypeModel)ifExists.UnitFurnishType;
					unitRequest.UnitType = (UnitTypeModel)ifExists.UnitType;
					unitRequest.LeaseFrom = ifExists.LeaseFrom.ToString();
					unitRequest.LeaseTo = ifExists.LeaseTo.ToString();
					unitRequest.UnitPrice = ifExists.UnitPrice;
					unitRequest.NumberOfBedRoom = ifExists.NumberOfBedRoom;
					unitRequest.NumberOfBathroom = ifExists.NumberOfBathroom;
					unitRequest.Description = ifExists.Description;
					unitRequest.UnitStatus = (UnitStatusModel)ifExists.UnitStatus;
					unitRequest.UnitSoldDate = ifExists.UnitSoldDate.ToString();
					if (ifExists.User != null)
						unitRequest.UserId = ifExists.User.UserId.ToString();

					if (ifExists.UnitDocs != null)
					{
						List<UnitDocModel> UnitDocs = new List<UnitDocModel>();

						foreach (var item in ifExists.UnitDocs)
						{
							UnitDocModel UnitDoc = new UnitDocModel()
							{
								UnitDocId = Guid.NewGuid().ToString(),
								File = ByteString.CopyFrom(item?.File),
								FileName = item?.FileName,
								FileType = item?.FileType
							};
							UnitDocs.Add(UnitDoc);
						}
						unitRequest.UnitDocs.Add(UnitDocs);
					}
					return await Task.FromResult(unitRequest);
				}
				else
				{
					unitRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(unitRequest);
				}
			}
			catch (Exception ex)
			{
				UnitRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetUnitById
		[Authorize(Roles = "SuperAdministrator,Administrator,SecurityGuard,ManagementAdmin")]
		public override async Task<OwnerTenantIfo> GetOwnerAndTententUnitById(UnitLookupModel request, ServerCallContext context)
		{
			try
			{
				OwnerTenantIfo unitRequest = new();
				var ifExists = await _db.Units.Where(i => i.UnitId == Guid.Parse(request.UnitId)).Include(r => r.UnitDocs).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					//Owner Info

					var owner = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

					if(owner != null)
					{
					UserRequest ownerinfo = new UserRequest();
						ownerinfo.FirstName = owner.FirstName;
						ownerinfo.LastName = owner.LastName;
						ownerinfo.PhoneNumber = owner.PhoneNumber;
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
						unitRequest.Owner = Tenantinfo;

					}


					return await Task.FromResult(unitRequest);
				}
				else
				{
					unitRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(unitRequest);
				}
			}
			catch (Exception ex)
			{
				OwnerTenantIfo model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetUnitDocById
		public override async Task<UnitDocModel> GetUnitDocById(UnitDocLookUpModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.UnitDocs.Where(i => i.UnitDocId == Guid.Parse(request.UnitDocId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					UnitDocModel UnitDoc = new UnitDocModel()
					{
						UnitDocId = ifExists.UnitDocId.ToString(),
						File = ByteString.CopyFrom(ifExists?.File),
						FileName = ifExists?.FileName,
						FileType = ifExists?.FileType
					};
					return await Task.FromResult(UnitDoc);
				}
				else
				{
					return await Task.FromResult(new UnitDocModel()
					{
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitDocModel
				{
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}

		}
		#endregion

		#region DeleteUnit
		[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,ManagementAdmin")]
		public override async Task<UnitResponse> DeleteUnit(UnitLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Units.Where(x => x.UnitId == Guid.Parse(request.UnitId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new UnitResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				var unitDocList = await _db.UnitDocs.Where(x => x.Unit == ifExists).ToListAsync();
				if (unitDocList.Count != 0)
				{
					_db.UnitDocs.RemoveRange(unitDocList);
					await _db.SaveChangesAsync();
				}

				_db.Units.Remove(ifExists);
				await _db.SaveChangesAsync();


				return await Task.FromResult(new UnitResponse
				{
					IsOk = true,
					Response = $"Unit deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region DeleteAllUnits
		[Authorize(Roles = "SuperAdministrator,Administrator,UnitAdmin,ManagementAdmin")]
		public override async Task<UnitResponse> DeleteAllUnit(UnitListLookupModel request, ServerCallContext context)
		{
			try
			{
				var building = new Building();

				if (request.BuildingId != null)
				{
					building = await _db.Buildings.FindAsync(Guid.Parse(request.BuildingId));
				}

				var ifExists = await _db.Units.Where(x => x.Building == building).ToListAsync();

				if (ifExists == null)
					return await Task.FromResult(new UnitResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				foreach (var item in ifExists)
				{
					var unitDocList = await _db.UnitDocs.Where(x => x.Unit == item).ToListAsync();
					if (unitDocList.Count != 0)
					{
						_db.UnitDocs.RemoveRange(unitDocList);
						await _db.SaveChangesAsync();
					}
				}

				_db.Units.RemoveRange(ifExists);
				await _db.SaveChangesAsync();

				if (building != null)
				{
					building.IsUnitCreated = false;
					_db.Buildings.Update(building);
					await _db.SaveChangesAsync();
				}

				return await Task.FromResult(new UnitResponse
				{
					IsOk = true,
					Response = $"Unit deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new UnitResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
