using EquipmentDesk.Web.Controllers;
using EquipmentDesk.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// The demo keeps its data in a small SQLite file beside the app.
var databasePath = Path.Combine(builder.Environment.ContentRootPath, "equipmentdesk.db");
builder.Services.AddDbContext<EquipmentDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Equipment") ?? $"Data Source={databasePath}"));
builder.Services.AddScoped<EquipmentStore>();
builder.Services.AddSingleton(TimeProvider.System);

// Sign-in, through ASP.NET Core Identity. It keeps the sign-ins in the same
// database, stores passwords as slow hashes, and counts wrong tries.
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        // Length is the only password rule. Rules about digits, capitals and
        // symbols make passwords harder to remember, not harder to guess.
        options.Password.RequiredLength = AccountController.PasswordMin;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        // Five wrong passwords in a row lock that sign-in for 15 minutes.
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<EquipmentDbContext>();

// The sign-in cookie. Identity already makes it unreadable to scripts and
// unsendable from other sites; this names it and points it at our pages.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "EquipmentDesk.SignIn";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// Bring the database up to date, and add the demo data the first time.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<EquipmentStore>().PrepareAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// A missing page, or any other bare error, gets a proper page of its own.
app.UseStatusCodePagesWithReExecute("/Home/StatusPage/{0}");

app.UseHttpsRedirection();
app.UseRouting();

// Who is signed in, then whether they may see the page. In that order.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Every page needs someone signed in, except the few marked [AllowAnonymous]:
// signing in, registering, and the pages for errors and missing addresses.
// The stylesheet and the 3D viewer are not affected, because they are served
// by MapStaticAssets above, not by a controller.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets()
    .RequireAuthorization();

app.Run();

// Lets the tests start the app. Top-level statements produce a Program class
// that another project can only use if it is declared public.
public partial class Program
{
}