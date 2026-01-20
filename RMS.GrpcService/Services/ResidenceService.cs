using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
	[AllowAnonymous]
	public class ResidenceService : RpcResidence.RpcResidenceBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public ResidenceService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region Insert
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ResidenceResponse> InsertResidence(ResidenceRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Residences.Where(x => x.ResidenceName == request.ResidenceName).FirstOrDefaultAsync();

				if (ifExists == null)
				{
					 

					#region Residence
					Residence residence = new Residence()
					{
						ResidenceId = Guid.NewGuid(),
						ResidenceName = request.ResidenceName,
						ResidenceType = (ResidenceType)request.ResidenceType,
						PhoneNumber = request.PhoneNumber,
						OfficeNumber = request.OfficeNumber,
						EmailAddress = request.EmailAddress,
						Address1 = request.Address1,
						Address2 = request.Address2,
						City = request.City,
						State = (StateList)request.State,
						ZipCode = request.ZipCode,
						Country = request.Country,
						Description = request.Description,
						Status = (Status)request.Status,
						Price = request.Price,
						DateCreated = DateTime.Now,
						SubscriptionStart = request.SubscriptionStart,
						SubscriptionEnd = request.SubscriptionEnd,
					};

					_db.Residences.Add(residence);
					await _db.SaveChangesAsync();
					#endregion

					#region Add Building Relationship
					if (request.ResBuilding.Count != 0)
					{
						foreach (var building in request.ResBuilding)
						{
							var getBuilding = await _db.Buildings.FindAsync(Guid.Parse(building.BuildingId));
							if (getBuilding != null)
							{
								getBuilding.Residence = residence;
								_db.Buildings.Update(getBuilding);
								await _db.SaveChangesAsync();
							}

						}
					}
					#endregion

					#region Add Management Relationship
					if (request.ManagementId != Guid.Empty.ToString())
					{
						var getManagement = await _db.Managements.FindAsync(Guid.Parse(request.ManagementId));
						if (getManagement != null)
						{
							getManagement.Residence = residence;
							_db.Managements.Update(getManagement);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					#region Residence Facility Stuff
					if (request.ResFacility != null)
					{
						foreach (var item in request.ResFacility)
						{
							var facility = await _db.Facilitys.Where(x => x.FacilityId == Guid.Parse(item.FacilityId)).FirstOrDefaultAsync();

							ResidenceFacility residenceFacility = new ResidenceFacility()
							{
								ResidenceFacilityId = Guid.NewGuid(),
								Residence = residence,
								Facility = facility,
								DateCreated = DateTime.Now
							};

							_db.ResidenceFacilities.Add(residenceFacility);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					#region Residence Document Stuff
					if (request.ResidenceDocs != null)
					{
						foreach (var item in request.ResidenceDocs)
						{
							ResidenceDoc residenceDoc = new ResidenceDoc()
							{
								ResidenceDocId = Guid.NewGuid(),
								File = item.File.ToArray(),
								FileName = item.FileName,
								FileType = item.FileType,
								Residence = residence
							};

							_db.ResidenceDocs.Add(residenceDoc);
							await _db.SaveChangesAsync();
						}
					}
					#endregion


					#region Parking
					var parkingcount = request.VisitorParking;

					if (parkingcount != 0)
					{
						for (int i = 1; i <= parkingcount; i++)
						{
							Parking parking = new Parking();
							parking.ParkingId = Guid.NewGuid();
							parking.ParkingNumber = i;
							parking.ParkingName = "Visitor Parking " + i;
							parking.ResidenceId = residence.ResidenceId;
							_db.Parkings.Add(parking);
							await _db.SaveChangesAsync();
						}

					}
					var Residencecount = request.Residencecount;

					if (Residencecount != 0)
					{
						for (int i = 1; i <= Residencecount; i++)
						{
							UnitParking parking = new UnitParking();
							parking.UnitParkingId = Guid.NewGuid();
							parking.ParkingNumber = i;
							parking.ParkingName = "Residence Parking " + i;
							parking.ResidenceId = residence.ResidenceId;
							_db.UnitParkings.Add(parking);
							await _db.SaveChangesAsync();
						}

					}
					 

					#endregion

					return await Task.FromResult(new ResidenceResponse
					{
						Response = $"Your residence {request.ResidenceName} created successfully.",
						IsOk = true
					});
				}
				else
				{
					return await Task.FromResult(new ResidenceResponse
					{
						IsOk = false,
						Error = new() { Message = $"Residence Name Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ResidenceResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateResidence
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<ResidenceResponse> UpdateResidence(ResidenceRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Residences.Where(x => x.ResidenceId == Guid.Parse(request.ResidenceId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					#region Residence
					if (request.ResidenceName != null)
						ifExists.ResidenceName = request.ResidenceName;
					else ifExists.ResidenceName = ifExists.ResidenceName;

					if ((ResidenceType)request.ResidenceType != ResidenceType.RTNull)
						ifExists.ResidenceType = (ResidenceType)request.ResidenceType;
					else ifExists.ResidenceType = ifExists.ResidenceType;

					if (request.PhoneNumber != null)
						ifExists.PhoneNumber = request.PhoneNumber;
					else ifExists.PhoneNumber = ifExists.PhoneNumber;

					if (request.OfficeNumber != null)
						ifExists.OfficeNumber = request.OfficeNumber;
					else ifExists.OfficeNumber = ifExists.OfficeNumber;

					if (request.EmailAddress != null)
						ifExists.EmailAddress = request.EmailAddress;
					else ifExists.EmailAddress = ifExists.EmailAddress;

					if (request.Address1 != null)
						ifExists.Address1 = request.Address1;
					else ifExists.Address1 = ifExists.Address1;

					if (request.Address2 != null)
						ifExists.Address2 = request.Address2;
					else ifExists.Address2 = ifExists.Address2;

					if (request.City != null)
						ifExists.City = request.City;
					else ifExists.City = ifExists.City;

					if ((StateList)request.State != StateList.Empty)
						ifExists.State = (StateList)request.State;
					else ifExists.State = ifExists.State;

					if (request.ZipCode != 0)
						ifExists.ZipCode = request.ZipCode;
					else ifExists.ZipCode = ifExists.ZipCode;

					if (request.Country != null)
						ifExists.Country = request.Country;
					else ifExists.Country = ifExists.Country;

					if (request.Description != null)
						ifExists.Description = request.Description;
					else ifExists.Description = ifExists.Description;

					if ((Status)request.Status != Status.Null)
						ifExists.Status = (Status)request.Status;
					else ifExists.Status = ifExists.Status;

					if (request.Price != 0)
						ifExists.Price = request.Price;
					else ifExists.Price = ifExists.Price;

					if (request.SubscriptionStart != null)
						ifExists.SubscriptionStart = request.SubscriptionStart;
					else ifExists.SubscriptionStart = ifExists.SubscriptionStart;

					if (request.SubscriptionEnd != null)
						ifExists.SubscriptionEnd = request.SubscriptionEnd;
					else ifExists.SubscriptionEnd = ifExists.SubscriptionEnd;

					ifExists.DateModified = DateTime.Now;

					_db.Residences.Update(ifExists);
					await _db.SaveChangesAsync();
					#endregion

					#region Building
					if (request.ResBuilding != null)
					{
						var buildings = await _db.Buildings.Where(x => x.Residence == ifExists).ToListAsync();
						// Remove Existing Relationship
						foreach (var building in buildings)
						{
							building.Residence = null;
							_db.Buildings.Update(building);
							await _db.SaveChangesAsync();
						}

						// Update Relationship
						foreach (var building in request.ResBuilding)
						{
							var getBuilding = await _db.Buildings.FindAsync(Guid.Parse(building.BuildingId));
							if (getBuilding != null)
							{
								getBuilding.Residence = ifExists;
								_db.Buildings.Update(getBuilding);
								await _db.SaveChangesAsync();
							}
						}
					}
					#endregion

					#region Management
					if (request.ManagementId != null)
					{
						var getManagement = await _db.Managements.Where(x => x.Residence == ifExists).FirstOrDefaultAsync();
						// Remove Existing Relationship
						if (getManagement != null)
						{
							getManagement.Residence = null;
							_db.Managements.Update(getManagement);
							await _db.SaveChangesAsync();
						}

						var management = await _db.Managements.FindAsync(Guid.Parse(request.ManagementId));
						if (management != null)
						{
							management.Residence = ifExists;
							_db.Managements.Update(management);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					#region Residence Documents
					if (request.ResidenceDocs.Count() != 0)
					{
						var resDocs = await _db.ResidenceDocs.Where(x => x.Residence == ifExists).ToListAsync();
						if (resDocs != null)
						{
							_db.ResidenceDocs.RemoveRange(resDocs);
							await _db.SaveChangesAsync();
						}

						foreach (var item in request.ResidenceDocs)
						{
							ResidenceDoc residenceDoc = new ResidenceDoc()
							{
								ResidenceDocId = Guid.NewGuid(),
								File = item.File.ToArray(),
								FileName = item.FileName,
								FileType = item.FileType,
								Residence = ifExists
							};

							_db.ResidenceDocs.Add(residenceDoc);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					#region Facility
					if (request.ResFacility != null)
					{
						var residenceFacilities = await _db.ResidenceFacilities.Where(x => x.Residence == ifExists).ToListAsync();
						if (residenceFacilities != null)
						{
							_db.ResidenceFacilities.RemoveRange(residenceFacilities);
							await _db.SaveChangesAsync();
						}

						foreach (var item in request.ResFacility)
						{
							var facility = await _db.Facilitys.Where(x => x.FacilityId == Guid.Parse(item.FacilityId)).FirstOrDefaultAsync();

							ResidenceFacility residenceFacility = new ResidenceFacility()
							{
								ResidenceFacilityId = Guid.NewGuid(),
								Residence = ifExists,
								Facility = facility,
								DateModified = DateTime.Now
							};

							_db.ResidenceFacilities.Add(residenceFacility);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					return await Task.FromResult(new ResidenceResponse
					{
						IsOk = true,
						Response = $"Your resident {request.ResidenceName} profile updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new ResidenceResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Residence profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ResidenceResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetResidenceById
		//[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]	
		[AllowAnonymous]
		public override async Task<ResidenceRequest> GetResidenceById(ResidenceLookupModel request, ServerCallContext context)
		{
			try
			{
				ResidenceRequest residenceRequest = new();

				var ifExists = await _db.Residences.Where(i => i.ResidenceId == Guid.Parse(request.ResidenceId)).Include(r => r.ResidenceDocs).Include(m => m.Managements).Include(b => b.Buildings).Include(f => f.ResidenceFacilities).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					residenceRequest.ResidenceId = ifExists.ResidenceId.ToString();
					residenceRequest.ResidenceName = ifExists.ResidenceName;
					residenceRequest.ResidenceType = (ResidenceTypeModel)ifExists.ResidenceType;
					residenceRequest.PhoneNumber = ifExists.PhoneNumber;
					residenceRequest.OfficeNumber = ifExists.OfficeNumber;
					residenceRequest.EmailAddress = ifExists.EmailAddress;
					residenceRequest.Address1 = ifExists.Address1;
					residenceRequest.Address2 = ifExists.Address2;
					residenceRequest.City = ifExists.City;
					residenceRequest.State = (StateListModel)ifExists.State;
					residenceRequest.ZipCode = ifExists.ZipCode;
					residenceRequest.Country = ifExists.Country;
					residenceRequest.Description = ifExists.Description;
					residenceRequest.Status = (StatusModel)ifExists.Status;
					residenceRequest.Price = ifExists.Price;
					residenceRequest.SubscriptionStart = ifExists.SubscriptionStart;
					residenceRequest.SubscriptionEnd = ifExists.SubscriptionEnd;

					if (ifExists.Buildings != null)
					{
						List<ResBuilding> resBuildings = new List<ResBuilding>();
						foreach (var building in ifExists.Buildings)
						{
							ResBuilding resBuilding = new ResBuilding()
							{
								BuildingId = building.BuildingId.ToString(),
								BuildingName = building.BuildingName,
								BuildingPrefix = building.BuildingPrefix,
								TotalFloor = building.TotalFloor,
								UnitPerFloor = building.UnitPerFloor,
								Description = building.Description,
								Status = (StatusModel)building.Status,
								IsUnitCreated = building.IsUnitCreated,
								DateCreated = building.DateCreated.ToString(),
								DateModified = building.DateModified.ToString()
							};
							resBuildings.Add(resBuilding);
						}
						residenceRequest.ResBuilding.Add(resBuildings);
					}

					if (ifExists.Managements != null)
					{
						foreach (var management in ifExists.Managements)
						{
							residenceRequest.ManagementId = management.ManagementId.ToString();
							residenceRequest.ManagementName = management.Name;
						}
					}

					if (ifExists.ResidenceFacilities != null)
					{
						List<ResFacility> residenceFacilitys = new List<ResFacility>();

						foreach (var residenceFacility in ifExists.ResidenceFacilities)
						{
							if (residenceFacility.Facility != null)
							{
								ResFacility resFacility = new ResFacility()
								{
									FacilityId = residenceFacility.Facility?.FacilityId.ToString(),
									FacilityName = residenceFacility.Facility?.Name
								};
								residenceFacilitys.Add(resFacility);
							}
						}
						residenceRequest.ResFacility.Add(residenceFacilitys);
					}

					if (ifExists.ResidenceDocs != null)
					{
						List<ResidenceDocModel> residenceDocs = new List<ResidenceDocModel>();

						foreach (var item in ifExists.ResidenceDocs)
						{
							ResidenceDocModel residenceDoc = new ResidenceDocModel()
							{
								ResidenceDocId = item.ResidenceDocId.ToString(),
								File = ByteString.CopyFrom(item?.File),
								FileName = item?.FileName,
								FileType = item?.FileType
							};
							residenceDocs.Add(residenceDoc);
						}
						residenceRequest.ResidenceDocs.Add(residenceDocs);
					}

					return await Task.FromResult(residenceRequest);
				}
				else
				{
					residenceRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(residenceRequest);
				}
			}
			catch (Exception ex)
			{
				ResidenceRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion
		 
		#region GetAllResidences
		//[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<ResidencesList> GetAllResidences(Empty request, ServerCallContext context)
		{
			ResidencesList obj = new ResidencesList();
			try
			{
				List<ResidenceRequest> residentList = new List<ResidenceRequest>();

				var residences = await _db.Residences.Include(r => r.ResidenceDocs).Include(f => f.ResidenceFacilities).Include(m => m.Managements).Include(b => b.Buildings).ToListAsync();

				if (residences.Count != 0)
				{
					foreach (var item in residences)
					{
						ResidenceRequest residenceRequest = new ResidenceRequest()
						{
							ResidenceId = item.ResidenceId.ToString(),
							ResidenceName = item.ResidenceName,
							ResidenceType = (ResidenceTypeModel)item.ResidenceType,
							PhoneNumber = item.PhoneNumber,
							OfficeNumber = item.OfficeNumber,
							EmailAddress = item.EmailAddress,
							Address1 = item.Address1,
							Address2 = item.Address2,
							City = item.City,
							State = (StateListModel)item.State,
							ZipCode = item.ZipCode,
							Country = item.Country,
							Description = item.Description,
							Status = (StatusModel)item.Status,
							Price = item.Price,
							SubscriptionStart = item.SubscriptionStart,
							SubscriptionEnd = item.SubscriptionEnd,
						};

						if (item.Buildings != null)
						{
							List<ResBuilding> resBuildings = new List<ResBuilding>();
							foreach (var building in item.Buildings)
							{
								ResBuilding resBuilding = new ResBuilding()
								{
									BuildingId = building.BuildingId.ToString(),
									BuildingName = building.BuildingName,
									BuildingPrefix = building.BuildingPrefix,
									TotalFloor = building.TotalFloor,
									UnitPerFloor = building.UnitPerFloor,
									Description = building.Description,
									Status = (StatusModel)building.Status,
									IsUnitCreated = building.IsUnitCreated,
									DateCreated = building.DateCreated.ToString(),
									DateModified = building.DateModified.ToString()
								};
								resBuildings.Add(resBuilding);
							}
							residenceRequest.ResBuilding.Add(resBuildings);
						}

						if (item.Managements != null)
						{
							foreach (var management in item.Managements)
							{
								residenceRequest.ManagementId = management.ManagementId.ToString();
								residenceRequest.ManagementName = management.Name;
							}
						}

						if (item.ResidenceFacilities != null)
						{
							List<ResFacility> resFacilities = new List<ResFacility>();

							foreach (var residenceFacility in item.ResidenceFacilities)
							{

								if (residenceFacility.Facility != null)
								{
									ResFacility resFacility = new ResFacility()
									{
										FacilityId = residenceFacility.Facility?.FacilityId.ToString(),
										FacilityName = residenceFacility.Facility?.Name
									};
									resFacilities.Add(resFacility);
								}
							}

							residenceRequest.ResFacility.Add(resFacilities);
						}

						if (item.ResidenceDocs != null)
						{
							List<ResidenceDocModel> residenceDocList = new List<ResidenceDocModel>();

							foreach (var doc in item.ResidenceDocs)
							{
								ResidenceDocModel residenceDoc = new ResidenceDocModel()
								{
									ResidenceDocId = doc.ResidenceDocId.ToString(),
									File = ByteString.CopyFrom(doc?.File),
									FileName = doc?.FileName,
									FileType = doc?.FileType
								};
								residenceDocList.Add(residenceDoc);
							}

							residenceRequest.ResidenceDocs.Add(residenceDocList);
						}

						residentList.Add(residenceRequest);

					}
					obj.Items.AddRange(residentList);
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

		#region GetResidenceDocById
		public override async Task<ResidenceDocModel> GetResidenceDocById(ResidenceDocLookUpModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.ResidenceDocs.Where(i => i.ResidenceDocId == Guid.Parse(request.ResidenceDocId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					ResidenceDocModel residenceDoc = new ResidenceDocModel()
					{
						ResidenceDocId = ifExists.ResidenceDocId.ToString(),
						File = ByteString.CopyFrom(ifExists?.File),
						FileName = ifExists?.FileName,
						FileType = ifExists?.FileType
					};

					return await Task.FromResult(residenceDoc);
				}
				else
				{
					return await Task.FromResult(new ResidenceDocModel()
					{
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ResidenceDocModel
				{
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}

		}
		#endregion

		#region DeleteResidence
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<ResidenceResponse> DeleteResidence(ResidenceLookupModel request, ServerCallContext context)
		{
			var ifExists = await _db.Residences.Where(x => x.ResidenceId == Guid.Parse(request.ResidenceId)).FirstOrDefaultAsync();

			if (ifExists == null)
				return await Task.FromResult(new ResidenceResponse()
				{
					IsOk = false,
					Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
				});

			try
			{
				var resDocList = await _db.ResidenceDocs.Where(x => x.Residence == ifExists).ToListAsync();
				if (resDocList != null)
				{
					_db.ResidenceDocs.RemoveRange(resDocList);
					await _db.SaveChangesAsync();
				}

				var resBuilding = await _db.Buildings.Where(x => x.Residence == ifExists).ToListAsync();
				if (resBuilding != null)
				{
					_db.Buildings.RemoveRange(resBuilding);
					await _db.SaveChangesAsync();
				}

				var resManagement = await _db.Managements.Where(x => x.Residence == ifExists).FirstOrDefaultAsync();
				if (resManagement != null)
				{
					var managementDocList = await _db.ManagementDocs.Where(x => x.Management == resManagement).ToListAsync();
					if (managementDocList != null)
					{
						_db.ManagementDocs.RemoveRange(managementDocList);
						await _db.SaveChangesAsync();
					}

					_db.Managements.Remove(resManagement);
					await _db.SaveChangesAsync();
				}

				var residenceFacilities = await _db.ResidenceFacilities.Where(x => x.Residence == ifExists).ToListAsync();
				if (residenceFacilities != null)
				{
					_db.ResidenceFacilities.RemoveRange(residenceFacilities);
					await _db.SaveChangesAsync();
				}

				_db.Residences.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new ResidenceResponse
				{
					IsOk = true,
					Response = $"Resident Profile deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new ResidenceResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion




		#region GetAllResidences
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<ResidencesParkingList> GetResidenceAvailableParkingListById(ResidenceLookupModel request, ServerCallContext context)
		{
			ResidencesParkingList obj = new ResidencesParkingList();
			try
			{
				List<ResidenceParkingResponse> residentList = new List<ResidenceParkingResponse>();

				var residences = await _db.Parkings.Where(i => i.ResidenceId == Guid.Parse(request.ResidenceId)).OrderBy(i => i.ParkingNumber).ToListAsync();

				if (residences.Count != 0)
				{
					foreach (var item in residences)
					{
						if (item.VisitorId == Guid.Empty)
						{
							ResidenceParkingResponse residenceRequest = new ResidenceParkingResponse()
							{
								ParkingId = item.ParkingId.ToString(),
								ResidenceId = item.ResidenceId.ToString(),
								ParkingNumber = item.ParkingNumber,
								ParkingName = item.ParkingName,
								VisitorId = item.VisitorId.ToString(),
								CheckInDateTime = item.CheckInDateTime.ToString(),
								CheckOutDateTime = item.CheckOutDateTime.ToString(),

							};

							residentList.Add(residenceRequest);
						}


					}
					obj.Items.AddRange(residentList);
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

		#region GetAllResidences
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<ResidencesParkingList> GetResidenceAvailableParkingListForuserById(ResidenceLookupModel request, ServerCallContext context)
		{
			ResidencesParkingList obj = new ResidencesParkingList();
			try
			{
				List<ResidenceParkingResponse> residentList = new List<ResidenceParkingResponse>();

				var residences = await _db.UnitParkings.Where(i => i.ResidenceId == Guid.Parse(request.ResidenceId)).OrderBy(i => i.ParkingNumber).ToListAsync();

				if (residences.Count != 0)
				{
					foreach (var item in residences)
					{
						if (item.UnitId == Guid.Empty)
						{
							ResidenceParkingResponse residenceRequest = new ResidenceParkingResponse()
							{
								ParkingId = item.UnitParkingId.ToString(),
								ResidenceId = item.ResidenceId.ToString(),
								ParkingNumber = item.ParkingNumber,
								ParkingName = item.ParkingName, 

							};

							residentList.Add(residenceRequest);
						}


					}
					obj.Items.AddRange(residentList);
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

		#region GetResidenceAllParkingListById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,SecurityGuard,User")]
		public override async Task<ResidencesParkingList> GetResidenceAllParkingListById(ResidenceLookupModel request, ServerCallContext context)
		{
			ResidencesParkingList obj = new ResidencesParkingList();
			try
			{
				List<ResidenceParkingResponse> residentList = new List<ResidenceParkingResponse>();

				var residences = await _db.UnitParkings.Where(i => i.ResidenceId == Guid.Parse(request.ResidenceId)).OrderBy(i => i.ParkingNumber).ToListAsync();

				if (residences.Count != 0)
				{
					foreach (var item in residences)
					{
						var unit = await _db.Units.Where(i => i.UnitId ==  item.UnitId).FirstOrDefaultAsync();
						 
							ResidenceParkingResponse residenceRequest = new ResidenceParkingResponse()
							{
								ParkingId = item.UnitParkingId.ToString(),
								ResidenceId = item.ResidenceId.ToString(),
								ParkingNumber = item.ParkingNumber,
								ParkingName = item.ParkingName,
																 

							};
                        if (unit != null)
                        {
							residenceRequest.VisitorId = unit.UnitPrefix!.ToString()+" "+ unit.UnitFloorNumber!.ToString()+" " + unit.UnitNumber!.ToString();
                        }

                        residentList.Add(residenceRequest);
						 


					}
					obj.Items.AddRange(residentList);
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
	}
}
