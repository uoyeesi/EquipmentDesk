using EquipmentDesk.Web.Data;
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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Lets the tests start the app. Top-level statements produce a Program class
// that another project can only use if it is declared public.
public partial class Program
{
}