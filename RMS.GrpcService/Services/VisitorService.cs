using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using RMS.Utility.Models.Enum;
using System.Data;
using System.Net;
using System.Runtime.ConstrainedExecution;
using System.Security.Policy;
using System.Xml.Linq;

namespace RMS.GrpcService.Services
{
	public class VisitorService : RpcVisitor.RpcVisitorBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public VisitorService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region UserInsertVisitor
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorResponse> UserInsertVisitor(VisitorRequest request, ServerCallContext context)
		{
			try
			{
				#region Visitor Stuff

				
				var unituser = await _db.Units.Where(i => i.User!.UserId ==Guid.Parse(request.UserId) || i.Tenant == Guid.Parse(request.UserId)).Include(i => i.User).FirstOrDefaultAsync();

                if (unituser != null)
                {
					var user = new User();
					var residence = new Residence();
					var building = new Building();
					var unit = new Unit();

					if (request.UserId != null && request.UserId != "" && request.ResidenceId != null && request.ResidenceId != "")
					{
						user = await _db.Users.FindAsync(Guid.Parse(request.UserId));
						residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
						unit = unituser;
						building = await _db.Buildings.Where(i => i.BuildingId == unit!.Building!.BuildingId).SingleOrDefaultAsync();
					}

					Visitor Visitor = new Visitor()
					{
						VisitorId = Guid.NewGuid(),
						Residence = residence,
						Building = building,
						Unit = unit,
						Name = request.Name,
						ICNumber = request.ICNumber,
						PerpouseOfVisit = (RMS.Utility.Models.Enum.PerpouseOfVisit)request.PerpouseOfVisit,
						VisitBy = (RMS.Utility.Models.Enum.VisitBy)request.VisitBy,
						VehicleNumber = request.VehicleNumber,
						IsPreVisit = true,
						User = user,
						IsCheckIn = false,
						IsCheckOut = false,
					};

					_db.Visitors.Add(Visitor);
					await _db.SaveChangesAsync();
					return await Task.FromResult(new VisitorResponse
					{
						IsOk = true,
						//Response = $"Visitor {request.Name} added successfully."
						Response = $"Invitation has been successfully saved. Kindly Proceed to share the invitation screenshot with the visitor."
					});

				}
				else
				{
					return await Task.FromResult(new VisitorResponse
					{
						IsOk = true,
						Response = $"Sorry You don't have Property."
					});

				}

               

			 

				 

				#endregion

			

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new VisitorResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region InsertVisitor
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorResponse> InsertVisitor(VisitorRequest request, ServerCallContext context)
		{
			try
			{
				#region Visitor Stuff

				var user = new User();
				var residence = new Residence();
				var building = new Building();
				var unit = new Unit();
				SendNotification notification = new SendNotification();
				var userunit = await _db.Units.Where(i => i.UnitId == Guid.Parse(request.UnitId) && i.User != null).SingleOrDefaultAsync();
				if (userunit != null)
				{

					if (request.UserId != null && request.UserId != "" && request.ResidenceId != null && request.ResidenceId != "")
					{
						user = await _db.Users.FindAsync(Guid.Parse(request.UserId));
						residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
						unit = await _db.Units.FindAsync(Guid.Parse(request.UnitId));
						building = await _db.Buildings.Where(i => i.BuildingId == unit!.Building!.BuildingId).SingleOrDefaultAsync();
					}

					Visitor Visitor = new Visitor()
					{
						VisitorId = Guid.NewGuid(),
						Residence = residence,
						Building = building,
						Unit = unit,
						Name = request.Name,
						ICNumber = request.ICNumber,
						PerpouseOfVisit = (RMS.Utility.Models.Enum.PerpouseOfVisit)request.PerpouseOfVisit,
						VisitBy = (RMS.Utility.Models.Enum.VisitBy)request.VisitBy,
						VehicleNumber = request.VehicleNumber,
						IsPreVisit = request.IsPreVisit,
						ParkingId = request.ParkingId != "" ? Guid.Parse(request!.ParkingId!) : Guid.Empty,
						CheckIn = DateTime.Now,
						User = user,
						IsCheckIn = true,
						IsCheckOut = false,
						File = request.ICProof.ToByteArray()
					};
					_ = notification.HitNotification(user!.DeviceToken!, "Visitor : " + request.Name, request.PerpouseOfVisit.ToString());
					_db.Visitors.Add(Visitor);
					await _db.SaveChangesAsync();

                    //Parking
                    if (request.ParkingId != "")
                    {
						var parking = await _db.Parkings.Where(i => i.ParkingId == Guid.Parse(request.ParkingId)).FirstOrDefaultAsync();
						if (parking != null)
						{
							parking.VisitorId = Visitor.VisitorId;
							await _db.SaveChangesAsync();

						}
					}

                   

				}
				else
				{
					return await Task.FromResult(new VisitorResponse
					{
						IsOk = true,
						Response = $"Sorry You don't have Property in the residence"
					});

				}


                #endregion

                return await Task.FromResult(new VisitorResponse
				{
					IsOk = true,
					Response = $"Visitor {request.Name} added successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new VisitorResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateVisitor
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorResponse> UpdateVisitor(VisitorRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Visitors.Where(x => x.VisitorId == Guid.Parse(request.VisitorId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if (request.Name != null)
						ifExists.Name = request.Name;
					else ifExists.Name = ifExists.Name;

				 

					if (request.VehicleNumber != null)
						ifExists.VehicleNumber = request.VehicleNumber;
					else ifExists.VehicleNumber = ifExists.VehicleNumber;
 

					_db.Visitors.Update(ifExists);
					await _db.SaveChangesAsync();

					return await Task.FromResult(new VisitorResponse
					{
						IsOk = true,
						Response = $"Your Visitor {request.Name} updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new VisitorResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Visitor record.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new VisitorResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GuardUpdateVisitor
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorResponse> GuardUpdateVisitor(VisitorRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Visitors.Where(x => x.VisitorId == Guid.Parse(request.VisitorId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
                    if (request.IsCheckIn)
                    {
						ifExists.IsCheckIn = true;
						ifExists.CheckIn = DateTime.Now;
					}
                    else
                    {
						ifExists.IsCheckOut = true;
						ifExists.CheckOut = DateTime.Now;

					}
                    if (request.ICProof != null)
                    {
						ifExists.File = request.ICProof.ToByteArray();

					}


                    _db.Visitors.Update(ifExists);
					await _db.SaveChangesAsync();

					var parking = await _db.Parkings.Where(i => i.ParkingId ==  ifExists!.ParkingId).FirstOrDefaultAsync();
                    if (parking != null)
                    {
						parking.VisitorId = Guid.Empty;
						await _db.SaveChangesAsync();
					}

                    return await Task.FromResult(new VisitorResponse
					{
						IsOk = true,
						Response = $"You have successfully updated the pre visitor."
					});
				}
				else
				{
					return await Task.FromResult(new VisitorResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Visitor record.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new VisitorResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetVisitorById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorRequest> GetVisitorById(VisitorLookupModel request, ServerCallContext context)
		{
			try
			{
				VisitorRequest visitorRequest = new();
				var ifExists = await _db.Visitors.Where(i => i.VisitorId == Guid.Parse(request.VisitorId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					visitorRequest.VisitorId = ifExists.VisitorId.ToString();
					visitorRequest.Name = ifExists.Name;					 
					visitorRequest.VehicleNumber = ifExists.VehicleNumber;
					visitorRequest.ResidenceId = ifExists.Residence!.ResidenceName;
					visitorRequest.BuildingId = ifExists.Building!.BuildingName;
					visitorRequest.UnitId = ifExists.Unit!.UnitPrefix + ifExists.Unit.UnitFloorNumber + ifExists.Unit.UnitNumber;
					visitorRequest.ICNumber = ifExists.ICNumber;
					visitorRequest.PerpouseOfVisit = (PerpouseOfVisitModel)ifExists.PerpouseOfVisit;
					visitorRequest.VisitBy = (VisitByModel)ifExists.VisitBy;
					visitorRequest.IsPreVisit = ifExists.IsPreVisit;
					visitorRequest.IsCheckIn = ifExists.IsCheckIn;
					visitorRequest.IsCheckOut = ifExists.IsCheckOut;


					return await Task.FromResult(visitorRequest);
				}
				else
				{
					visitorRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(visitorRequest);
				}
			}
			catch (Exception ex)
			{
				VisitorRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion


		#region FilterGetAllVisitors
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> FilterGetAllVisitors(VisitorRequest request, ServerCallContext context)
		{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();
				DateTime FromDate = DateTime.Parse(request.DateCreated);
				DateTime ToDate = DateTime.Parse(request.DateModified);
				var residence = new Residence();

				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));

				}

				//var visitors = await _db.Visitors.Where(x => x.Residence == residence).ToListAsync();

				var visitors = await _db.Visitors.Where(x => x.Residence!.ResidenceId == residence!.ResidenceId && x.CheckIn >= FromDate.Date && x.CheckIn <= ToDate.Date).OrderByDescending(i => i.CheckIn).ToListAsync();

				if (request.BuildingId != Guid.Empty.ToString())
				{
					visitors = await _db.Visitors.Where(x => x.Building!.BuildingId == Guid.Parse(request.BuildingId) && x.Residence!.ResidenceId == residence!.ResidenceId && x.CheckIn >= FromDate.Date && x.CheckIn <= ToDate.Date).OrderByDescending(i => i.CheckIn).ToListAsync();
				}
				if (request.UnitId != Guid.Empty.ToString())
				{
					visitors = await _db.Visitors.Where(x => x.Unit!.UnitId == Guid.Parse(request.UnitId) && x.Residence!.ResidenceId == residence!.ResidenceId && x.CheckIn >= FromDate.Date && x.CheckIn <= ToDate.Date).OrderByDescending(i => i.CheckIn).ToListAsync();
				}

				if (request.BuildingId != Guid.Empty.ToString() && request.UnitId != Guid.Empty.ToString())
				{
					visitors = await _db.Visitors.Where(x => x.Unit!.UnitId == Guid.Parse(request.UnitId) && x.Building!.BuildingId == Guid.Parse(request.BuildingId) && x.Residence!.ResidenceId == residence!.ResidenceId && x.CheckIn >= FromDate.Date && x.CheckIn <= ToDate.Date).OrderByDescending(i => i.CheckIn).ToListAsync();
				}

                //Status
                if (request.Status == "1")
                {
					visitors = visitors.Where(i => i.IsCheckOut == false).ToList();
				}
				if (request.Status == "2")
				{
					visitors = visitors.Where(i => i.IsCheckOut == true).ToList();
				}

				


				if (visitors.Count != 0)
				{
					foreach (var visitor in visitors)
					{
						var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
						var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();
						var parking = await _db.Parkings.Where(x => x.ParkingId == visitor!.ParkingId!).SingleOrDefaultAsync();

						VisitorRequest visitorRequest = new VisitorRequest()
						{
							VisitorId = visitor.VisitorId.ToString(),
							Name = visitor.Name,
							VehicleNumber = visitor.VehicleNumber,
							ResidenceId = residence!.ResidenceName,
							BuildingId = Building!.BuildingName,
							UnitId = Unit!.UnitPrefix + Unit.UnitFloorNumber + Unit.UnitNumber,
							ICNumber = visitor.ICNumber,
							PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
							VisitBy = (VisitByModel)visitor.VisitBy,
							IsPreVisit = visitor.IsPreVisit,
							ParkingId = parking != null ? parking!.ParkingNumber!.ToString() : "",
							IsCheckIn = visitor.IsCheckIn,
							IsCheckOut = visitor.IsCheckOut,
							CheckIn = visitor.CheckIn.ToString(),
							CheckOut = visitor.CheckOut.ToString(),
							ICProof = ByteString.CopyFrom(visitor.File),

						};

						visitorList.Add(visitorRequest);
					}
					obj.Items.AddRange(visitorList);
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



		#region GetAllVisitors
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> GetAllVisitors(ResidenceVisitorLookupModel request, ServerCallContext context)
		{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();

				var residence = new Residence();
				 
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
					 
				}

				var visitors = await _db.Visitors.Where(x => x.Residence == residence ).ToListAsync();

				if (visitors.Count != 0)
				{
					foreach (var visitor in visitors)
					{
						var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
						var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();
						 

						VisitorRequest visitorRequest = new VisitorRequest()
						{
							VisitorId = visitor.VisitorId.ToString(),
							Name = visitor.Name,
							VehicleNumber = visitor.VehicleNumber,
							ResidenceId = residence!.ResidenceName,
							BuildingId = Building!.BuildingName,
							UnitId = Unit!.UnitPrefix + Unit.UnitFloorNumber + Unit.UnitNumber,
							ICNumber = visitor.ICNumber,
							PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
							VisitBy = (VisitByModel)visitor.VisitBy,
							IsPreVisit = visitor.IsPreVisit,
							ParkingId = visitor.ParkingId.ToString(),
							IsCheckIn = visitor.IsCheckIn,
							IsCheckOut = visitor.IsCheckOut,
							CheckIn = visitor.CheckIn.ToString(),
							CheckOut = visitor.CheckOut.ToString(),
							ICProof = ByteString.CopyFrom(visitor.File),

						};

						visitorList.Add(visitorRequest);
					}
					obj.Items.AddRange(visitorList);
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

		#region GetAllCheckInVisitors
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> GetAllCheckOutVisitors(ResidenceVisitorLookupModel request, ServerCallContext context)
			{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var visitors = await _db.Visitors.Where(x => x.Residence == residence && x.IsCheckOut == true).ToListAsync();

				if (visitors.Count != 0)
				{
					foreach (var visitor in visitors)
					{
						var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
						var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();
						var parking = await _db.Parkings.Where(x => x.ParkingId == visitor!.ParkingId!).SingleOrDefaultAsync();
						var ifExists = await _db.Units.Where(i => i.UnitId == visitor!.Unit!.UnitId).Include(r => r.UnitDocs).FirstOrDefaultAsync();
						OwnerTenantIfo unitRequest = new();
						if (ifExists != null)
						{
							//Owner Info

							var owner = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

							if (owner != null)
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


							 
						}

						VisitorRequest visitorRequest = new VisitorRequest()
						{
							VisitorId = visitor.VisitorId.ToString(),
							Name = visitor.Name,
							VehicleNumber = visitor.VehicleNumber,
							ResidenceId = residence.ResidenceName,
							BuildingId = Building.BuildingName,
							UnitId = Unit.UnitPrefix + Unit.UnitFloorNumber + Unit.UnitNumber,
							ICNumber = visitor.ICNumber,
							PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
							VisitBy = (VisitByModel)visitor.VisitBy,
							IsPreVisit = visitor.IsPreVisit,
							ParkingId = parking != null ? parking!.ParkingNumber!.ToString() :"",
							CheckOut = visitor.CheckOut.ToString(),
							OwnerTenantIfo = unitRequest,

						};

						visitorList.Add(visitorRequest);
					}
					obj.Items.AddRange(visitorList);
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

		#region GetAllCheckInVisitors
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> GetAllCheckInVisitors(ResidenceVisitorLookupModel request, ServerCallContext context)
		{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var visitors = await _db.Visitors.Where(x => x.Residence == residence && x.IsCheckIn == true && x.IsCheckOut == false).ToListAsync();



				if (visitors.Count != 0)
				{
					foreach (var visitor in visitors)
					{
						var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
						var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();
						var parking = await _db.Parkings.Where(x => x.ParkingId == visitor!.ParkingId!).SingleOrDefaultAsync();
						var ifExists = await _db.Units.Where(i => i.UnitId == visitor!.Unit!.UnitId).Include(r => r.UnitDocs).FirstOrDefaultAsync();
						OwnerTenantIfo unitRequest = new();
						if (ifExists != null)
						{
							//Owner Info

							var owner = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

							if (owner != null)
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



						}


						VisitorRequest visitorRequest = new VisitorRequest()
						{
							VisitorId = visitor.VisitorId.ToString(),
							Name = visitor.Name,
							VehicleNumber = visitor.VehicleNumber,
							ResidenceId = residence.ResidenceName,
							BuildingId = Building.BuildingName,
							UnitId = Unit.UnitPrefix+ Unit.UnitFloorNumber+ Unit.UnitNumber,							 
							ICNumber = visitor.ICNumber,
							PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
							VisitBy = (VisitByModel)visitor.VisitBy,							 
							IsPreVisit = visitor.IsPreVisit,							 
							ParkingId = parking != null ?  parking!.ParkingNumber!.ToString() : "0",
							CheckIn = visitor.CheckIn.ToString(),
							OwnerTenantIfo = unitRequest,

						};

						visitorList.Add(visitorRequest);
					}
					obj.Items.AddRange(visitorList);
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

		#region GetAllCheckInVisitors
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> GetAllOvernightParkingVisitors(ResidenceVisitorLookupModel request, ServerCallContext context)
		{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var visitors = await _db.Visitors.Where(x => x.Residence == residence && x.IsCheckIn == true && x.IsCheckOut == false && x.CheckIn != DateTime.Now).ToListAsync();



				if (visitors.Count != 0)
				{
					foreach (var visitor in visitors)
					{
						var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
						var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();
						var parking = await _db.Parkings.Where(x => x.ParkingId == visitor!.ParkingId!).SingleOrDefaultAsync();
						var ifExists = await _db.Units.Where(i => i.UnitId == visitor!.Unit!.UnitId).Include(r => r.UnitDocs).FirstOrDefaultAsync();

                        if (parking != null)
                        {
							OwnerTenantIfo unitRequest = new();
							if (ifExists != null)
							{
								//Owner Info

								var owner = await _db.Users.Where(i => i.UserId == ifExists.User!.UserId).FirstOrDefaultAsync();

								if (owner != null)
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



							}


							VisitorRequest visitorRequest = new VisitorRequest()
							{
								VisitorId = visitor.VisitorId.ToString(),
								Name = visitor.Name,
								VehicleNumber = visitor.VehicleNumber,
								ResidenceId = residence.ResidenceName,
								BuildingId = Building.BuildingName,
								UnitId = Unit.UnitPrefix + Unit.UnitFloorNumber + Unit.UnitNumber,
								ICNumber = visitor.ICNumber,
								PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
								VisitBy = (VisitByModel)visitor.VisitBy,
								IsPreVisit = visitor.IsPreVisit,
								ParkingId = parking != null ? parking!.ParkingNumber!.ToString() : "0",
								CheckIn = visitor.CheckIn.ToString(),
								OwnerTenantIfo = unitRequest,

							};

							visitorList.Add(visitorRequest);

						}
                       
					}
					obj.Items.AddRange(visitorList);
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

		#region GetAllVisitorsByUserId
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<VisitorsList> GetAllVisitorsByUserId(VisitorRequest request, ServerCallContext context)
		{
			VisitorsList obj = new VisitorsList();
			try
			{
				List<VisitorRequest> visitorList = new List<VisitorRequest>();

				var residence = new Residence();
				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var unituser = await _db.Units.Where(x => x.User!.UserId ==  Guid.Parse(request.UserId) || x.Tenant == Guid.Parse(request.UserId)).Include(i => i.User).FirstOrDefaultAsync();

                if (unituser != null)
                {
					var visitors = await _db.Visitors.Where(x => x.Residence == residence && x.Unit!.UnitId == unituser!.UnitId).ToListAsync();

					if (visitors.Count != 0)
					{
						foreach (var visitor in visitors)
						{
							var Building = await _db.Buildings.Where(x => x.BuildingId == visitor!.Building!.BuildingId).SingleOrDefaultAsync();
							var Unit = await _db.Units.Where(x => x.UnitId == visitor!.Unit!.UnitId).SingleOrDefaultAsync();

							VisitorRequest visitorRequest = new VisitorRequest()
							{
								VisitorId = visitor.VisitorId.ToString(),
								Name = visitor.Name,
								VehicleNumber = visitor.VehicleNumber,
								ResidenceId = residence.ResidenceName,
								BuildingId = Building.BuildingName,
								UnitId = Unit.UnitPrefix + Unit.UnitFloorNumber + Unit.UnitNumber,
								ICNumber = visitor.ICNumber,
								PerpouseOfVisit = (PerpouseOfVisitModel)visitor.PerpouseOfVisit,
								VisitBy = (VisitByModel)visitor.VisitBy,
								IsPreVisit = visitor.IsPreVisit,
								ParkingId = visitor.ParkingId.ToString(),
								CheckIn = visitor.CheckIn.ToString(),

							};

							visitorList.Add(visitorRequest);
						}
						obj.Items.AddRange(visitorList);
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

		#region DeleteVisitor
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<VisitorResponse> DeleteVisitor(VisitorLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Visitors.Where(x => x.VisitorId == Guid.Parse(request.VisitorId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new VisitorResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				_db.Visitors.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new VisitorResponse
				{
					IsOk = true,
					Response = $"Visitor deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new VisitorResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

	}
}
