using Microsoft.Extensions.DependencyInjection.Extensions;
using RMS.Utility.Models;

var builder = WebApplication.CreateBuilder(args);

#region Bind appsettings.json data to Model
// Below 3 Line Bind appsettings.json data to Model
AuthConfig authConfig = new AuthConfig();
builder.Configuration.Bind("JwtAuthentication", authConfig);
builder.Services.AddSingleton(authConfig);
#endregion


// Add services to the container.
builder.Services.AddControllersWithViews().AddRazorRuntimeCompilation();

builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.CheckConsentNeeded = context => true;
    options.MinimumSameSitePolicy = SameSiteMode.None;
});

#region WrongUrl Redirect to Login Page Cookie
//builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(x => { x.LoginPath = "/"; });
//builder.Services.AddMvc();
//builder.Services.AddControllersWithViews(x => { x.Filters.Add(new AuthorizeFilter()); });
#endregion

builder.Services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddRazorPages();

// Session Purpose
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

//builder.Services.ConfigureApplicationCookie(options =>
//{
//    // Cookie settings
//    options.Cookie.HttpOnly = true;
//    options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
//    options.LoginPath = "/SignIn/SignIn";
//    options.LogoutPath = "/SignIn/SignIn";
//    options.SlidingExpiration = true;
//    options.Cookie.Name = ".RMSApp";
//});

builder.Services.AddCors(options =>
{
    options.AddPolicy("cors", policy =>
    {
        policy.AllowAnyMethod().AllowAnyHeader().AllowAnyOrigin().WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding");
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Home/Error");
//    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
//    app.UseHsts();
//}

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseCookiePolicy();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllerRoute(
        name: "default",
        pattern: "{controller=Authentication}/{action=SignIn}/{id?}");
});

//app.MapControllerRoute(
//    name: "default",
//    pattern: "{controller=Authentication}/{action=SignIn}/{id?}");

app.Run();
