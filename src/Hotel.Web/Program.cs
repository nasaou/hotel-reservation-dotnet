using Hotel.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDir);
builder.Services.AddHotel(Path.Combine(dataDir, "hotel.db"), Path.Combine(dataDir, "logs", "emails.log"));
Directory.CreateDirectory(Path.Combine(dataDir, "logs"));
builder.Logging.AddProvider(new Hotel.Web.FileLoggerProvider(Path.Combine(dataDir, "logs", "app.log")));
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o => { o.LoginPath = "/Account/Login"; o.ExpireTimeSpan = TimeSpan.FromHours(8); });

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    DbSeeder.EnsureCreatedAndSeed(scope.ServiceProvider.GetRequiredService<HotelDbContext>(),
        scope.ServiceProvider.GetRequiredService<Hotel.Application.Abstractions.IPasswordHasher>());

if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
