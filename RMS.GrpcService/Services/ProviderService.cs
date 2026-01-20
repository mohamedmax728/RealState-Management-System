using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using System.Runtime.ConstrainedExecution;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class ProviderService : RpcSerProvider.RpcSerProviderBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public ProviderService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
        #endregion

        #region InsertSerProvider
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SerProviderResponse> InsertSerProvider(SerProviderRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.SerProviders.Where(x => x.CompanyName == request.CompanyName).FirstOrDefaultAsync();

                if (ifExists == null)
                {
					#region SerProvider Stuff

					var residence = new Residence();

					if (request.ResidenceId != null)
					{
						residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
					}

					SerProvider serProvider = new SerProvider()
                    {
                        SerProviderId = Guid.NewGuid(),
						CompanyName = request.CompanyName,
                        Description = request.Description,
                        PhoneNumber = request.PhoneNumber,
                        Link = request.Link,
                        Status = (Status)request.Status,
                        Logo = request.Logo.ToByteArray(),
                        Residence = residence,
                        Price = request.Price,
						Natureofbusiness = request.Natureofbusiness,
                        DateCreated = DateTime.Now
                    };

                    _db.SerProviders.Add(serProvider);
                    await _db.SaveChangesAsync();

                    #endregion                    

                    return await Task.FromResult(new SerProviderResponse
                    {
                        IsOk = true,
                        Response = $"Your Service Provider added successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new SerProviderResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Service Provider Title Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SerProviderResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateSerProvider
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<SerProviderResponse> UpdateSerProvider(SerProviderRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.SerProviders.Where(x => x.SerProviderId == Guid.Parse(request.SerProviderId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.CompanyName != null)
                        ifExists.CompanyName = request.CompanyName;
                    else ifExists.CompanyName = ifExists.CompanyName;

                    if (request.Description != null)
                        ifExists.Description = request.Description;
                    else ifExists.Description = ifExists.Description;

					if (request.PhoneNumber != null)
						ifExists.PhoneNumber = request.PhoneNumber;
					else ifExists.PhoneNumber = ifExists.PhoneNumber;

					if (request.Link != null)
						ifExists.Link = request.Link;
					else ifExists.Link = ifExists.Link;

					if (request.Price != null)
						ifExists.Price = request.Price;
					else ifExists.Price = ifExists.Price;

					if (request.Natureofbusiness != null)
						ifExists.Natureofbusiness = request.Natureofbusiness;
					else ifExists.Natureofbusiness = ifExists.Natureofbusiness;

					if ((Status)request.Status != Status.Null)
                        ifExists.Status = (Status)request.Status;
                    else ifExists.Status = ifExists.Status;

                    if (request.Logo.Count() != 0)
                        ifExists.Logo = request.Logo.ToByteArray();
                    else ifExists.Logo = ifExists.Logo;

                    ifExists.DateModified = DateTime.Now;

                    _db.SerProviders.Update(ifExists);
                    await _db.SaveChangesAsync();

                    return await Task.FromResult(new SerProviderResponse
                    {
                        IsOk = true,
                        Response = $"Service Provides details updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new SerProviderResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Service Provider Info.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SerProviderResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region GetSerProviderById
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SerProviderRequest> GetSerProviderById(SerProviderLookupModel request, ServerCallContext context)
        {
            try
            {
                SerProviderRequest serProvider = new();
                var ifExists = await _db.SerProviders.Where(i => i.SerProviderId == Guid.Parse(request.SerProviderId)).Include(u => u.Residence).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    serProvider.SerProviderId = ifExists.SerProviderId.ToString();
                    serProvider.CompanyName = ifExists.CompanyName;
                    serProvider.Description = ifExists.Description;
                    serProvider.PhoneNumber = ifExists.PhoneNumber;
                    serProvider.Link = ifExists.Link;
                    serProvider.Price = ifExists.Price;
                    serProvider.Natureofbusiness = ifExists.Natureofbusiness;
                    serProvider.Status = (StatusModel)ifExists.Status;
					if (ifExists.Residence != null)
					{
						ResidenceRequest residenceRequest = new ResidenceRequest()
						{
							ResidenceId = ifExists.Residence.ResidenceId.ToString(),
							ResidenceName = ifExists.Residence.ResidenceName,
						};
						serProvider.Residence = residenceRequest;
					}
					else
					{
						serProvider.Residence = null;
					}
					return await Task.FromResult(serProvider);
                }
                else
                {
                    serProvider.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(serProvider);
                }
            }
            catch (Exception ex)
            {
                SerProviderRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
        #endregion

        #region GetAllSerProviders
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User,Technician")]
        public override async Task<SerProvidersList> GetAllSerProviders(ResSerProviderLookupModel request, ServerCallContext context)
        {
            SerProvidersList obj = new SerProvidersList();
            try
            {
                List<SerProviderRequest> serProvidersList = new List<SerProviderRequest>();

                var residence = new Residence();

                if (request.ResidenceId != null)
                {
                    residence = await _db.Residences.FindAsync(Guid.Parse(request.ResidenceId));
                }

                var serProviders = await _db.SerProviders.Where(x => x.Residence == residence).Include(r => r.Residence).ToListAsync();

                if (serProviders.Count != 0)
                {
                    foreach (var ser in serProviders)
                    {
                        SerProviderRequest serProviderRequest = new SerProviderRequest()
                        {
                            SerProviderId = ser.SerProviderId.ToString(),
                            CompanyName = ser.CompanyName,
                            Logo = ByteString.CopyFrom(ser.Logo),
                            Description = ser.Description,
                            PhoneNumber = ser.PhoneNumber,
                            Link = ser.Link,
                            Price = ser.Price,
							Natureofbusiness = ser.Natureofbusiness,
                            Status = (StatusModel)ser.Status
                        };

                        if (ser.Residence != null)
                        {
                            ResidenceRequest residenceRequest = new ResidenceRequest()
                            {
                                ResidenceId = ser.Residence.ResidenceId.ToString(),
                                ResidenceName = ser.Residence.ResidenceName,
                            };
                            serProviderRequest.Residence = residenceRequest;
                        }
                        else
                        {
                            serProviderRequest.Residence = null;
                        }

                        serProvidersList.Add(serProviderRequest);
                    }
                    obj.Items.AddRange(serProvidersList);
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

        #region DeleteSerProvider
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<SerProviderResponse> DeleteSerProvider(SerProviderLookupModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.SerProviders.Where(x => x.SerProviderId == Guid.Parse(request.SerProviderId)).FirstOrDefaultAsync();

                if (ifExists == null)
                    return await Task.FromResult(new SerProviderResponse()
                    {
                        IsOk = false,
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });

                _db.SerProviders.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new SerProviderResponse
                {
                    IsOk = true,
                    Response = $"Service Provider deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new SerProviderResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

    }
}
