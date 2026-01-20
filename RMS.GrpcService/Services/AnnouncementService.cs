using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using RMS.GrpcService.Context;
using RMS.GrpcService.Utility;
using RMS.Utility.Models;
using System.Net;

namespace RMS.GrpcService.Services
{
	public class AnnouncementService : RpcAnnouncement.RpcAnnouncementBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;

		#endregion

		#region Constructor
		public AnnouncementService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertAnnouncement
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AnnouncementResponse> InsertAnnouncement(AnnouncementRequest request, ServerCallContext context)
		{
			try
			{
				#region Announcement Stuff
				var userList = new List<UserRequestData>();
				var residence = new Residence();
				SendNotification notification = new SendNotification();

				if (request.ResidenceId != null && request.ResidenceId != "")
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}
				

				if (Guid.Parse(request.Users) != Guid.Empty) //Only One user
				{

					var unitlist = await _db.Units.Where(i => i.UnitId == Guid.Parse(request.Users)).Include(i => i.User).FirstOrDefaultAsync();

					if (unitlist != null)
					{  
							var user = await _db.Users.FindAsync(unitlist!.User!.UserId);
							if (user != null)
							{
								userList.Add(new UserRequestData()
								{
									UserId = user.UserId.ToString(),
									FirstName = user.FirstName,
									LastName = user.LastName,
									Email = user.Email,
									NRIC = user.NRIC,
									Passport = user.Passport,

								});

								//Send Notification

								_ = notification.HitNotification(user.DeviceToken!, request.Title, request.Description); 
						}
						var jsonUserLists = JsonConvert.SerializeObject(userList, Formatting.None,
					new JsonSerializerSettings()
					{
						ReferenceLoopHandling = ReferenceLoopHandling.Ignore
					});


						Announcement announcements = new Announcement()
						{
							AnnouncementId = Guid.NewGuid(),
							Users = jsonUserLists,
							Residence = residence,
							Title = request.Title,
							Description = request.Description,
							CreatedByUserId = Guid.Parse(request.CreatedByUserId),
							DateCreated = DateTime.Now,
							AnnouncementType = (RMS.Utility.Models.Enum.AnnouncementType)request.AnnouncementType,

						};
						_db.Announcements.Add(announcements);
						await _db.SaveChangesAsync();


						if (request.AnnouncementDocs.Count != 0)
						{
							foreach (var item in request.AnnouncementDocs)
							{
								AnnouncementDocs AnnouncementDocs = new()
								{
									AnnouncementDocId = Guid.NewGuid(),
									File = item.File.ToArray(),
									FileName = item.FileName,
									FileType = item.FileType,
									Announcement = announcements
								};

								_db.AnnouncementDocs.Add(AnnouncementDocs);
								await _db.SaveChangesAsync();
							}
						}


					}


				}
				else //Full Building User
				{
					var unitlist = await _db.Units.Where(i => i.Building!.BuildingId == Guid.Parse(request.Building) && i.UnitStatus == UnitStatus.Sold).Include(i => i.User).ToListAsync();

					if (unitlist.Count != 0)
					{
						foreach (var item in unitlist)
						{
							var user = await _db.Users.FindAsync(item.User!.UserId);
							if (user != null)
							{
								userList.Add(new UserRequestData()
								{
									UserId = user.UserId.ToString(),
									FirstName = user.FirstName,
									LastName = user.LastName,
									Email = user.Email,
									NRIC = user.NRIC,
									Passport = user.Passport,

								});

								//Send Notification

								_ = notification.HitNotification(user.DeviceToken!, request.Title, request.Description);



							}
						}
						var jsonUserList = JsonConvert.SerializeObject(userList, Formatting.None,
							new JsonSerializerSettings()
							{
								ReferenceLoopHandling = ReferenceLoopHandling.Ignore
							});


						Announcement announcement = new Announcement()
						{
							AnnouncementId = Guid.NewGuid(),
							Users = jsonUserList,
							Residence = residence,
							Title = request.Title,
							Description = request.Description,
							CreatedByUserId = Guid.Parse(request.CreatedByUserId),
							DateCreated = DateTime.Now,
							AnnouncementType = (RMS.Utility.Models.Enum.AnnouncementType)request.AnnouncementType,

						};
						_db.Announcements.Add(announcement);
						await _db.SaveChangesAsync();


						if (request.AnnouncementDocs.Count != 0)
						{
							foreach (var item in request.AnnouncementDocs)
							{
								AnnouncementDocs AnnouncementDocs = new()
								{
									AnnouncementDocId = Guid.NewGuid(),
									File = item.File.ToArray(),
									FileName = item.FileName,
									FileType = item.FileType,
									Announcement = announcement
								};

								_db.AnnouncementDocs.Add(AnnouncementDocs);
								await _db.SaveChangesAsync();
							}
						}



					}


				}



				#endregion

				return await Task.FromResult(new AnnouncementResponse
				{
					IsOk = true,
					Response = $"Announcement created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AnnouncementResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateAnnouncement
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<AnnouncementResponse> UpdateAnnouncement(AnnouncementRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Announcements.Where(x => x.AnnouncementId == Guid.Parse(request.AnnouncementId)).FirstOrDefaultAsync();

				var userList = new List<UserRequestData>();
				if (request.UserList.Count != 0)
				{
					foreach (var item in request.UserList)
					{
						var user = await _db.Users.FindAsync(Guid.Parse(item.UserId));
						if (user != null)
						{
							userList.Add(new UserRequestData()
							{
								UserId = user.UserId.ToString(),
								FirstName = user.FirstName,
								LastName = user.LastName,
								Email = user.Email,
								NRIC = user.NRIC,
								Passport = user.Passport,
							});
						}
					}
				}

				var jsonUserList = JsonConvert.SerializeObject(userList, Formatting.None,
						new JsonSerializerSettings()
						{
							ReferenceLoopHandling = ReferenceLoopHandling.Ignore
						});

				if (ifExists != null)
				{
					if (request.Title != null)
						ifExists.Title = request.Title;
					else ifExists.Title = ifExists.Title;

					if (request.Description != null)
						ifExists.Description = request.Description;
					else ifExists.Description = ifExists.Description;

					if (request.Users != null)
						ifExists.Users = jsonUserList;
					else ifExists.Users = ifExists.Users;

                    if (request.AnnouncementType != AnnouncementTypeModel.AnnouncementNill)
                        ifExists.AnnouncementType = (RMS.Utility.Models.Enum.AnnouncementType)request.AnnouncementType;
                    else ifExists.AnnouncementType = ifExists.AnnouncementType;

                     

					ifExists.DateModified = DateTime.Now;

					_db.Announcements.Update(ifExists);
					await _db.SaveChangesAsync();

					#region Announcement Documents
					if (request.AnnouncementDocs.Count() != 0)
					{
						var docList = await _db.AnnouncementDocs.Where(x => x.Announcement == ifExists).ToListAsync();
						if (docList.Count != 0)
						{
							_db.AnnouncementDocs.RemoveRange(docList);
							await _db.SaveChangesAsync();
						}

						foreach (var item in request.AnnouncementDocs)
						{
							AnnouncementDocs announcementDoc = new()
							{
								AnnouncementDocId = Guid.NewGuid(),
								File = item.File.ToArray(),
								FileName = item.FileName,
								FileType = item.FileType,
								Announcement = ifExists
							};

							_db.AnnouncementDocs.Add(announcementDoc);
							await _db.SaveChangesAsync();
						}
					}
					#endregion

					return await Task.FromResult(new AnnouncementResponse
					{
						IsOk = true,
						Response = $"Announcement updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new AnnouncementResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating Announcement profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AnnouncementResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetAnnouncementById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AnnouncementRequest> GetAnnouncementById(AnnouncementLookupModel request, ServerCallContext context)
		{
			try
			{
				AnnouncementRequest announcementRequest = new();
				var ifExists = await _db.Announcements.Where(i => i.AnnouncementId == Guid.Parse(request.AnnouncementId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					announcementRequest.AnnouncementId = ifExists.AnnouncementId.ToString();
					announcementRequest.Title = ifExists.Title;
					announcementRequest.Description = ifExists.Description;
					announcementRequest.AnnouncementType = (AnnouncementTypeModel)ifExists.AnnouncementType;

					// Users
					if (ifExists.Users != null)
					{
						var deserUser = JsonConvert.DeserializeObject<List<UserRequestData>>(ifExists.Users);
						if (deserUser != null)
						{
							announcementRequest.UserList.Add(deserUser);
						}
					}

					if (ifExists.AnnouncementDocs != null)
					{
						List<AnnouncementDocsModel> announcementDocs = new List<AnnouncementDocsModel>();

						foreach (var item in ifExists.AnnouncementDocs)
						{
							AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
							{
								AnnouncementDocId = item.AnnouncementDocId.ToString(),
								File = ByteString.CopyFrom(item?.File),
								FileName = item?.FileName,
								FileType = item?.FileType
							};
							announcementDocs.Add(announcementDoc);
						}
						announcementRequest.AnnouncementDocs.Add(announcementDocs);
					}

					return await Task.FromResult(announcementRequest);
				}
				else
				{
					announcementRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(announcementRequest);
				}
			}
			catch (Exception ex)
			{
				AnnouncementRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
        #endregion

        #region GetAnnouncementByUserId
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<AnnouncementsList> GetAnnouncementByUserId(AnnouncementRequest request, ServerCallContext context)
        {
            AnnouncementsList obj = new AnnouncementsList();
            try
            {
                List<AnnouncementRequest> announcementList = new List<AnnouncementRequest>(); 

                var announcements = await _db.Announcements.Where(x => x.Users.Contains(request.Users) && x.AnnouncementType == RMS.Utility.Models.Enum.AnnouncementType.Announcement).ToListAsync();

                if (announcements.Count != 0)
                {
                    foreach (var Announcement in announcements)
                    {
                        AnnouncementRequest announcementRequest = new AnnouncementRequest()
                        {
                            AnnouncementId = Announcement.AnnouncementId.ToString(),
                            Title = Announcement.Title,
                            Description = Announcement.Description,
                            DateCreated = Announcement.DateCreated.ToString(),
                            AnnouncementType = (AnnouncementTypeModel)Announcement.AnnouncementType,
                        };
                        // Users
                        if (Announcement.Users != null)
                        {
                            var deserUser = JsonConvert.DeserializeObject<List<UserRequestData>>(Announcement.Users);
                            if (deserUser != null)
                            {
                                announcementRequest.UserList.Add(deserUser);
                            }
                        }
                        // Docs
                        if (Announcement.AnnouncementDocs != null)
                        {
                            List<AnnouncementDocsModel> announcementDocs = new List<AnnouncementDocsModel>();

                            foreach (var item in Announcement.AnnouncementDocs)
                            {
                                AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
                                {
                                    AnnouncementDocId = item.AnnouncementDocId.ToString(),
                                    File = ByteString.CopyFrom(item?.File),
                                    FileName = item?.FileName,
                                    FileType = item?.FileType
                                };
                                announcementDocs.Add(announcementDoc);
                            }
                            announcementRequest.AnnouncementDocs.Add(announcementDocs);
                        }

                        announcementList.Add(announcementRequest);
                    }
                    obj.Items.AddRange(announcementList);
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

        #region GetNoticeByUserId
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<AnnouncementsList> GetNoticeByUserId(AnnouncementRequest request, ServerCallContext context)
        {
            AnnouncementsList obj = new AnnouncementsList();
            try
            {
                List<AnnouncementRequest> announcementList = new List<AnnouncementRequest>();

                var announcements = await _db.Announcements.Where(x => x.Users.Contains(request.Users) && x.AnnouncementType == RMS.Utility.Models.Enum.AnnouncementType.Notice).ToListAsync();

                if (announcements.Count != 0)
                {
                    foreach (var Announcement in announcements)
                    {
                        AnnouncementRequest announcementRequest = new AnnouncementRequest()
                        {
                            AnnouncementId = Announcement.AnnouncementId.ToString(),
                            Title = Announcement.Title,
                            Description = Announcement.Description,
                            DateCreated = Announcement.DateCreated.ToString(),
                            AnnouncementType = (AnnouncementTypeModel)Announcement.AnnouncementType,
                        };
                        // Users
                        if (Announcement.Users != null)
                        {
                            var deserUser = JsonConvert.DeserializeObject<List<UserRequestData>>(Announcement.Users);
                            if (deserUser != null)
                            {
                                announcementRequest.UserList.Add(deserUser);
                            }
                        }
                        // Docs
                        if (Announcement.AnnouncementDocs != null)
                        {
                            List<AnnouncementDocsModel> announcementDocs = new List<AnnouncementDocsModel>();

                            foreach (var item in Announcement.AnnouncementDocs)
                            {
                                AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
                                {
                                    AnnouncementDocId = item.AnnouncementDocId.ToString(),
                                    File = ByteString.CopyFrom(item?.File),
                                    FileName = item?.FileName,
                                    FileType = item?.FileType
                                };
                                announcementDocs.Add(announcementDoc);
                            }
                            announcementRequest.AnnouncementDocs.Add(announcementDocs);
                        }

                        announcementList.Add(announcementRequest);
                    }
                    obj.Items.AddRange(announcementList);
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

        #region GetAnnouncementDocById
        public override async Task<AnnouncementDocsModel> GetAnnouncementDocById(AnnouncementDocLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.AnnouncementDocs.Where(i => i.AnnouncementDocId == Guid.Parse(request.AnnouncementDocId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
					{
						AnnouncementDocId = ifExists.AnnouncementDocId.ToString(),
						File = ByteString.CopyFrom(ifExists?.File),
						FileName = ifExists?.FileName,
						FileType = ifExists?.FileType
					};

					return await Task.FromResult(announcementDoc);
				}
				else
				{
					return await Task.FromResult(new AnnouncementDocsModel()
					{
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AnnouncementDocsModel
				{
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}

		}
		#endregion

		#region GetAllAnnouncements
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AnnouncementsList> GetAllAnnouncements(ResAnnouncementLookupModel request, ServerCallContext context)
		{
			AnnouncementsList obj = new AnnouncementsList();
			try
			{
				List<AnnouncementRequest> announcementList = new List<AnnouncementRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				var announcements = await _db.Announcements.Where(x => x.Residence == residence).ToListAsync();

				if (announcements.Count != 0)
				{
					foreach (var Announcement in announcements)
					{
						AnnouncementRequest announcementRequest = new AnnouncementRequest()
						{
							AnnouncementId = Announcement.AnnouncementId.ToString(),
							Title = Announcement.Title,
							Description = Announcement.Description,
                            AnnouncementType = (AnnouncementTypeModel)Announcement.AnnouncementType,
                            DateCreated = Announcement.DateCreated.ToString(),
                        };
						// Users
						if (Announcement.Users != null)
						{
							var deserUser = JsonConvert.DeserializeObject<List<UserRequestData>>(Announcement.Users);
							if (deserUser != null)
							{
								announcementRequest.UserList.Add(deserUser);
							}
						}
						// Docs
						if (Announcement.AnnouncementDocs != null)
						{
							List<AnnouncementDocsModel> announcementDocs = new List<AnnouncementDocsModel>();

							foreach (var item in Announcement.AnnouncementDocs)
							{
								AnnouncementDocsModel announcementDoc = new AnnouncementDocsModel()
								{
									AnnouncementDocId = item.AnnouncementDocId.ToString(),
									File = ByteString.CopyFrom(item?.File),
									FileName = item?.FileName,
									FileType = item?.FileType
								};
								announcementDocs.Add(announcementDoc);
							}
							announcementRequest.AnnouncementDocs.Add(announcementDocs);
						}

						announcementList.Add(announcementRequest);
					}
					obj.Items.AddRange(announcementList);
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

		#region DeleteAnnouncement
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<AnnouncementResponse> DeleteAnnouncement(AnnouncementLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.Announcements.Where(x => x.AnnouncementId == Guid.Parse(request.AnnouncementId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new AnnouncementResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				var announcementDocs = await _db.AnnouncementDocs.Where(x => x.Announcement == ifExists).ToListAsync();
				if (announcementDocs.Count != 0)
				{
					_db.AnnouncementDocs.RemoveRange(announcementDocs);
					await _db.SaveChangesAsync();
				}

				_db.Announcements.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new AnnouncementResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new AnnouncementResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
