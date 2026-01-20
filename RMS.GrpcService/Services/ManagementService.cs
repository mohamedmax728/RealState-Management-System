using Google.Protobuf;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RMS.GrpcService.Context;
using RMS.Utility.Models;
using System.Data;
using System.Net;
using Status = RMS.Utility.Models.Status;

namespace RMS.GrpcService.Services
{
    public class ManagementService : RpcManagement.RpcManagementBase
    {
        #region Private Prooperties
        private readonly AppDbContext _db;
        private readonly AuthConfig _authConfig;
        #endregion

        #region Constructor
        public ManagementService(AppDbContext db, AuthConfig authConfig)
        {
            _db = db;
            _authConfig = authConfig;
        }
        #endregion

        #region Insert
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<ManagementResponse> InsertManagement(ManagementRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Managements.Where(x => x.Name == request.Name).FirstOrDefaultAsync();

                if (ifExists == null)
                {
                    #region Management Stuff

                    Management management = new Management()
                    {
                        ManagementId = Guid.NewGuid(),
                        Name = request.Name,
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
                        DateCreated = DateTime.Now
                    };

                    _db.Managements.Add(management);
                    await _db.SaveChangesAsync();

                    #region Management Document Stuff
                    if (request.ManagementDocs != null)
                    {
                        foreach (var item in request.ManagementDocs)
                        {
                            ManagementDoc managementDoc = new ManagementDoc()
                            {
                                ManagementDocId = Guid.NewGuid(),
                                File = item.File.ToArray(),
                                FileName = item.FileName,
                                FileType = item.FileType,
                                Management = management
                            };

                            _db.ManagementDocs.Add(managementDoc);
                            await _db.SaveChangesAsync();
                        }
                    }
                    #endregion

                    #endregion

                    return await Task.FromResult(new ManagementResponse
                    {
                        IsOk = true,
                        Response = $"Your Management {request.Name} created successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new ManagementResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Management Name Already Exists.", Code = Convert.ToInt32(HttpStatusCode.Conflict), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new ManagementResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region UpdateManagement
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin,User")]
        public override async Task<ManagementResponse> UpdateManagement(ManagementRequest request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.Managements.Where(x => x.ManagementId == Guid.Parse(request.ManagementId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    if (request.Name != null)
                        ifExists.Name = request.Name;
                    else ifExists.Name = ifExists.Name;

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

                    ifExists.DateModified = DateTime.Now;

                    _db.Managements.Update(ifExists);
                    await _db.SaveChangesAsync();

                    if (request.ManagementDocs.Count() != 0)
                    {
                        var managementDocs = await _db.ManagementDocs.Where(x => x.Management == ifExists).ToListAsync();
                        if (managementDocs != null)
                        {
                            _db.ManagementDocs.RemoveRange(managementDocs);
                            await _db.SaveChangesAsync();
                        }

                        foreach (var item in request.ManagementDocs)
                        {
                            ManagementDoc ManagementDoc = new ManagementDoc()
                            {
                                ManagementDocId = Guid.NewGuid(),
                                File = item.File.ToArray(),
                                FileName = item.FileName,
                                FileType = item.FileType,
                                Management = ifExists
                            };

                            _db.ManagementDocs.Add(ManagementDoc);
                            await _db.SaveChangesAsync();
                        }

                    }

                    return await Task.FromResult(new ManagementResponse
                    {
                        IsOk = true,
                        Response = $"Your Management {request.Name} profile updated successfully."
                    });
                }
                else
                {
                    return await Task.FromResult(new ManagementResponse
                    {
                        IsOk = false,
                        Error = new() { Message = $"Error while updating Management profile.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }

            }
            catch (Exception ex)
            {
                return await Task.FromResult(new ManagementResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion

        #region GetManagementById
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<ManagementRequest> GetManagementById(ManagementLookupModel request, ServerCallContext context)
        {
            try
            {
                ManagementRequest managementRequest = new();
                var ifExists = await _db.Managements.Where(i => i.ManagementId == Guid.Parse(request.ManagementId)).Include(r => r.ManagementDocs).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    managementRequest.ManagementId = ifExists.ManagementId.ToString();
                    managementRequest.Name = ifExists.Name;
                    managementRequest.PhoneNumber = ifExists.PhoneNumber;
                    managementRequest.OfficeNumber = ifExists.OfficeNumber;
                    managementRequest.EmailAddress = ifExists.EmailAddress;
                    managementRequest.Address1 = ifExists.Address1;
                    managementRequest.Address2 = ifExists.Address2;
                    managementRequest.City = ifExists.City;
                    managementRequest.State = (StateListModel)ifExists.State;
                    managementRequest.ZipCode = ifExists.ZipCode;
                    managementRequest.Country = ifExists.Country;
                    managementRequest.Description = ifExists.Description;
                    managementRequest.Status = (StatusModel)ifExists.Status;

                    if (ifExists.ManagementDocs != null)
                    {
                        List<ManagementDocModel> managementDocs = new List<ManagementDocModel>();

                        foreach (var item in ifExists.ManagementDocs)
                        {
                            ManagementDocModel ManagementDoc = new ManagementDocModel()
                            {
                                ManagementDocId = Guid.NewGuid().ToString(),
                                File = ByteString.CopyFrom(item?.File),
                                FileName = item?.FileName,
                                FileType = item?.FileType
                            };
                            managementDocs.Add(ManagementDoc);
                        }
                        managementRequest.ManagementDocs.Add(managementDocs);
                    }
                    return await Task.FromResult(managementRequest);
                }
                else
                {
                    managementRequest.Error = new()
                    {
                        Message = "No record found. Invalid Id request.",
                        Code = (int)HttpStatusCode.NotFound,
                        IsOk = false
                    };
                    return await Task.FromResult(managementRequest);
                }
            }
            catch (Exception ex)
            {
                ManagementRequest model = new() { Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false } };
                return await Task.FromResult(model);
            }
        }
        #endregion

        #region GetAllManagements
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<ManagementsList> GetAllManagements(Empty request, ServerCallContext context)
        {
            ManagementsList obj = new ManagementsList();
            try
            {
                List<ManagementRequest> managementList = new List<ManagementRequest>();

                var managements = await _db.Managements.Include(r => r.ManagementDocs).ToListAsync();

                if (managements.Count != 0)
                {
                    foreach (var item in managements)
                    {
                        ManagementRequest managementRequest = new ManagementRequest()
                        {
                            ManagementId = item.ManagementId.ToString(),
                            Name = item.Name,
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
                        };

                        if (item.Residence != null)
                        {
                            ResidenceRequest residenceRequest = new ResidenceRequest()
                            {
                                ResidenceId = item.Residence.ResidenceId.ToString(),
                                ResidenceName = item.Residence.ResidenceName,
                            };
                            managementRequest.Residence = residenceRequest;
                        }
                        else
                        {
                            managementRequest.Residence = null;
                        }

                        if (item.ManagementDocs != null)
                        {
                            List<ManagementDocModel> managementDocList = new List<ManagementDocModel>();

                            foreach (var doc in item.ManagementDocs)
                            {
                                ManagementDocModel managementDoc = new ManagementDocModel()
                                {
                                    ManagementDocId = doc.ManagementDocId.ToString(),
                                    File = ByteString.CopyFrom(doc?.File),
                                    FileName = doc?.FileName,
                                    FileType = doc?.FileType
                                };
                                managementDocList.Add(managementDoc);
                            }

                            managementRequest.ManagementDocs.Add(managementDocList);
                        }

                        managementList.Add(managementRequest);

                    }
                    obj.Items.AddRange(managementList);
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

        #region GetManagementDocById
        public override async Task<ManagementDocModel> GetManagementDocById(ManagementDocLookUpModel request, ServerCallContext context)
        {
            try
            {
                var ifExists = await _db.ManagementDocs.Where(i => i.ManagementDocId == Guid.Parse(request.ManagementDocId)).FirstOrDefaultAsync();

                if (ifExists != null)
                {
                    ManagementDocModel managementDoc = new ManagementDocModel()
                    {
                        ManagementDocId = ifExists.ManagementDocId.ToString(),
                        File = ByteString.CopyFrom(ifExists?.File),
                        FileName = ifExists?.FileName,
                        FileType = ifExists?.FileType
                    };
                    return await Task.FromResult(managementDoc);
                }
                else
                {
                    return await Task.FromResult(new ManagementDocModel()
                    {
                        Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                    });
                }
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new ManagementDocModel
                {
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }

        }
        #endregion

        #region DeleteManagement
        [Authorize(Roles = "SuperAdministrator,Administrator,ManagementAdmin")]
        public override async Task<ManagementResponse> DeleteManagement(ManagementLookupModel request, ServerCallContext context)
        {
            var ifExists = await _db.Managements.Where(x => x.ManagementId == Guid.Parse(request.ManagementId)).FirstOrDefaultAsync();

            if (ifExists == null)
                return await Task.FromResult(new ManagementResponse()
                {
                    IsOk = false,
                    Error = new() { Message = $"No record found. Invalid Id Request.", Code = Convert.ToInt32(HttpStatusCode.NotFound), IsOk = false }
                });

            try
            {
                var managementDocList = await _db.ManagementDocs.Where(x => x.Management == ifExists).ToListAsync();
                if (managementDocList != null)
                {
                    _db.ManagementDocs.RemoveRange(managementDocList);
                    await _db.SaveChangesAsync();
                }

                _db.Managements.Remove(ifExists);
                await _db.SaveChangesAsync();

                return await Task.FromResult(new ManagementResponse
                {
                    IsOk = true,
                    Response = $"Management Profile deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return await Task.FromResult(new ManagementResponse
                {
                    IsOk = false,
                    Error = new() { Message = ex.Message + " " + ex.InnerException?.Message, Code = Convert.ToInt32(HttpStatusCode.InternalServerError), IsOk = false }
                });
            }
        }
        #endregion
    }
}
