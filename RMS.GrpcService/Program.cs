#region Add services to the container
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RMS.GrpcService.Authenticator;
using RMS.GrpcService.Context;
using RMS.GrpcService.Services;
using RMS.Utility.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

#region Ajith Stuff
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2Support", true);
AppContext.SetSwitch("System.Drawing.EnableUnixSupport", true);
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
#endregion

#region Interceptor
builder.Services.AddGrpc(options =>
{
	options.MaxSendMessageSize = null;
	options.MaxReceiveMessageSize = null;
	options.Interceptors.Add<AuthInterceptor>();
});
#endregion

#region Bind appsettings.json data to Model
// Below 3 Line Bind appsettings.json data to Model
AuthConfig authConfig = new AuthConfig();
builder.Configuration.Bind("JwtAuthentication", authConfig);
builder.Services.AddSingleton(authConfig);
#endregion

#region Jwt Configuration
// Below Jwt Authentication
builder.Services.AddAuthentication(options =>
{
	options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
	options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
	options.RequireHttpsMetadata = false;
	options.SaveToken = true;
	options.TokenValidationParameters = new TokenValidationParameters
	{
		ValidateIssuerSigningKey = true,
		IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(authConfig.AccessTokenSecret != null ? authConfig.AccessTokenSecret : "")),
		ValidIssuer = authConfig.Issuer,
		ValidateIssuer = false,
		ValidAudience = authConfig.Audience,
		ValidateAudience = false,
		ClockSkew = TimeSpan.Zero
	};
});
// Jwt AddAuthorization
builder.Services.AddAuthorization();
#endregion

#region Database Connection
// Database Connection
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
#endregion

// Add services to the container.
builder.Services.AddGrpc();
#endregion

#region HTTP request pipeline

var app = builder.Build();

#region Authentication & Authorization Jwt
app.UseAuthentication();
app.UseAuthorization();
#endregion

#region Grpc Service
app.MapGrpcService<UserService>();
app.MapGrpcService<ResidenceService>();
app.MapGrpcService<FacilityService>();
app.MapGrpcService<UnitService>();
app.MapGrpcService<TechnicianService>();
app.MapGrpcService<BuildingService>();
app.MapGrpcService<ManagementService>();
app.MapGrpcService<AuthenticationService>();
app.MapGrpcService<AccountsService>();
app.MapGrpcService<DocBannerService>();
app.MapGrpcService<ComplaintService>();
app.MapGrpcService<AnnouncementService>();
app.MapGrpcService<VisitorService>();
app.MapGrpcService<FacilityBookingService>();
app.MapGrpcService<ProviderService>();
app.MapGrpcService<CheckpointService>();
app.MapGrpcService<DashboardService>();
app.MapGrpcService<SlotService>();
app.MapGrpcService<InquiryService>();
app.MapGrpcService<CommiteeService>();
app.MapGrpcService<PanicService>();
#endregion

app.MapGet("/", () => "Welcome to RMS");
app.Run();

#endregion