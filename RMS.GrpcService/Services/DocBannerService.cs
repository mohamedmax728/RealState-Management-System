using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Net;

namespace RMS.GrpcService.Services
{
	public class DocBannerService : RpcDocBanner.RpcDocBannerBase
	{
		#region Private Prooperties
		private readonly AppDbContext _db;
		private readonly AuthConfig _authConfig;
		#endregion

		#region Constructor
		public DocBannerService(AppDbContext db, AuthConfig authConfig)
		{
			_db = db;
			_authConfig = authConfig;
		}
		#endregion

		#region InsertDocBanner
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<DocBannerResponse> InsertDocBanner(DocBannerRequest request, ServerCallContext context)
		{
			try
			{
				#region DocBanner Stuff
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}

				DocBanner docBanner = new DocBanner()
				{
					DocBannerId = Guid.NewGuid(),
					Residence = residence,
					Title = request.Title,
					Description = request.Description,
					DocBannerType = (DocBannerType)request.DocBannerType,
					DateCreated = DateTime.Now
				};
				_db.DocBanners.Add(docBanner);
				await _db.SaveChangesAsync();


				if (request.DocBannerDocs.Count != 0)
				{
					foreach (var item in request.DocBannerDocs)
					{
						DocBannerDocs docBannerDocs = new()
						{
							DocBannerDocsId = Guid.NewGuid(),
							File = item.File.ToArray(),
							FileName = item.FileName,
							FileType = item.FileType,
							DocBanner = docBanner
						};

						_db.DocBannerDocs.Add(docBannerDocs);
						await _db.SaveChangesAsync();
					}
				}

				#endregion

				return await Task.FromResult(new DocBannerResponse
				{
					IsOk = true,
					Response = $"{request.DocBannerType} created successfully."
				});

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new DocBannerResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region UpdateDocBanner
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
		public override async Task<DocBannerResponse> UpdateDocBanner(DocBannerRequest request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.DocBanners.Where(x => x.DocBannerId == Guid.Parse(request.DocBannerId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					if (request.Title != null)
						ifExists.Title = request.Title;
					else ifExists.Title = ifExists.Title;

					if (request.Description != null)
						ifExists.Description = request.Description;
					else ifExists.Description = ifExists.Description;

					if ((DocBannerType)request.DocBannerType != DocBannerType.bNone)
						ifExists.DocBannerType = (DocBannerType)request.DocBannerType;
					else ifExists.DocBannerType = ifExists.DocBannerType;

					ifExists.DateModified = DateTime.Now;

					_db.DocBanners.Update(ifExists);
					await _db.SaveChangesAsync();

					#region DocBanner Documents
					if (request.DocBannerDocs.Count() != 0)
					{
						var docBannerDocs = await _db.DocBannerDocs.Where(x => x.DocBanner == ifExists).ToListAsync();
						if (docBannerDocs != null)
						{
							_db.DocBannerDocs.RemoveRange(docBannerDocs);
							await _db.SaveChangesAsync();
						}

						foreach (var item in request.DocBannerDocs)
						{
							DocBannerDocs docBannerDoc = new()
							{
								DocBannerDocsId = Guid.NewGuid(),
								File = item.File.ToArray(),
								FileName = item.FileName,
								FileType = item.FileType,
								DocBanner = ifExists
							};

							_db.DocBannerDocs.Add(docBannerDoc);
							await _db.SaveChangesAsync();
						}
					}
					#endregion


					return await Task.FromResult(new DocBannerResponse
					{
						IsOk = true,
						Response = $"{request.DocBannerType} updated successfully."
					});
				}
				else
				{
					return await Task.FromResult(new DocBannerResponse
					{
						IsOk = false,
						Error = new() { Message = $"Error while updating DocBanner profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}

			}
			catch (Exception ex)
			{
				return await Task.FromResult(new DocBannerResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion

		#region GetDocBannerById
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<DocBannerRequest> GetDocBannerById(DocBannerLookupModel request, ServerCallContext context)
		{
			try
			{
				DocBannerRequest docBannerRequest = new();
				var ifExists = await _db.DocBanners.Where(i => i.DocBannerId == Guid.Parse(request.DocBannerId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					docBannerRequest.DocBannerId = ifExists.DocBannerId.ToString();
					docBannerRequest.Title = ifExists.Title;
					docBannerRequest.Description = ifExists.Description;
					docBannerRequest.DocBannerType = (DocBannerTypeModel)ifExists.DocBannerType;

					if (ifExists.DocBannerDocs != null)
					{
						List<DocBannerDocsModel> docBannerDocs = new List<DocBannerDocsModel>();

						foreach (var item in ifExists.DocBannerDocs)
						{
							DocBannerDocsModel docBannerDoc = new DocBannerDocsModel()
							{
								DocBannerDocsId = item.DocBannerDocsId.ToString(),
								File = ByteString.CopyFrom(item?.File),
								FileName = item?.FileName,
								FileType = item?.FileType
							};
							docBannerDocs.Add(docBannerDoc);
						}
						docBannerRequest.DocBannerDocs.Add(docBannerDocs);
					}

					return await Task.FromResult(docBannerRequest);
				}
				else
				{
					docBannerRequest.Error = new()
					{
						Message = "No record found. Invalid Id request.",
						Code = (int)HttpStatusCode.NotFound,
						IsOk = false
					};
					return await Task.FromResult(docBannerRequest);
				}
			}
			catch (Exception ex)
			{
				DocBannerRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
				return await Task.FromResult(model);
			}
		}
		#endregion

		#region GetDocBannerDocById
		public override async Task<DocBannerDocsModel> GetDocBannerDocById(DocBannerDocLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.DocBannerDocs.Where(i => i.DocBannerDocsId == Guid.Parse(request.DocBannerDocId)).FirstOrDefaultAsync();

				if (ifExists != null)
				{
					DocBannerDocsModel docBannerDoc = new DocBannerDocsModel()
					{
						DocBannerDocsId = ifExists.DocBannerDocsId.ToString(),
						File = ByteString.CopyFrom(ifExists?.File),
						FileName = ifExists?.FileName,
						FileType = ifExists?.FileType
					};

					return await Task.FromResult(docBannerDoc);
				}
				else
				{
					return await Task.FromResult(new DocBannerDocsModel()
					{
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});
				}
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new DocBannerDocsModel
				{
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}

		}
		#endregion

		#region GetAllDocBanners
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User,Technician,SecurityGuard")]
		public override async Task<DocBannersList> GetAllDocBanners(ResDocBannerLookupModel request, ServerCallContext context)
		{
			DocBannersList obj = new DocBannersList();
			try
			{
				List<DocBannerRequest> DocBannerList = new List<DocBannerRequest>();
				var residence = new Residence();

				if (request.ResidenceId != null)
				{
					residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
				}
				var DocBanners = await _db.DocBanners.Where(x => x.Residence == residence).ToListAsync();

				if (DocBanners.Count != 0)
				{
					foreach (var DocBanner in DocBanners)
					{
						DocBannerRequest docBannerRequest = new DocBannerRequest()
						{
							DocBannerId = DocBanner.DocBannerId.ToString(),
							Title = DocBanner.Title,
							Description = DocBanner.Description,
							DocBannerType = (DocBannerTypeModel)DocBanner.DocBannerType,
						};

						if (DocBanner.DocBannerDocs != null)
						{
							List<DocBannerDocsModel> docBannerDocs = new List<DocBannerDocsModel>();

							foreach (var item in DocBanner.DocBannerDocs)
							{
								DocBannerDocsModel docBannerDoc = new DocBannerDocsModel()
								{
									DocBannerDocsId = item.DocBannerDocsId.ToString(),
									File = ByteString.CopyFrom(item?.File),
									FileName = item?.FileName,
									FileType = item?.FileType
								};
								docBannerDocs.Add(docBannerDoc);
							}
							docBannerRequest.DocBannerDocs.Add(docBannerDocs);
						}

						DocBannerList.Add(docBannerRequest);
					}
					obj.Items.AddRange(DocBannerList);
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

		#region DeleteDocBanner
		[Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
		public override async Task<DocBannerResponse> DeleteDocBanner(DocBannerLookupModel request, ServerCallContext context)
		{
			try
			{
				var ifExists = await _db.DocBanners.Where(x => x.DocBannerId == Guid.Parse(request.DocBannerId)).FirstOrDefaultAsync();

				if (ifExists == null)
					return await Task.FromResult(new DocBannerResponse()
					{
						IsOk = false,
						Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
					});

				var docBannerDocs = await _db.DocBannerDocs.Where(x => x.DocBanner == ifExists).ToListAsync();
				if (docBannerDocs != null)
				{
					_db.DocBannerDocs.RemoveRange(docBannerDocs);
					await _db.SaveChangesAsync();
				}

				_db.DocBanners.Remove(ifExists);
				await _db.SaveChangesAsync();

				return await Task.FromResult(new DocBannerResponse
				{
					IsOk = true,
					Response = $"Record deleted successfully."
				});
			}
			catch (Exception ex)
			{
				return await Task.FromResult(new DocBannerResponse
				{
					IsOk = false,
					Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
				});
			}
		}
		#endregion
	}
}
