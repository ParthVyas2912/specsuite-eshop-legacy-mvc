using eShopModernized.Data;
using eShopModernized.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();
var databasePath = builder.Environment.EnvironmentName == "Testing"
    ? Path.Combine(Path.GetTempPath(), $"eshopmodernized-{Guid.NewGuid():N}.db")
    : Path.Combine(AppContext.BaseDirectory, "eshopmodernized.db");

builder.Services.AddDbContext<CatalogContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddSingleton<CatalogItemIdGenerator>();
builder.Services.AddSingleton<eShopModernized.Infrastructure.BinaryObjectSerializer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
    await context.Database.EnsureDeletedAsync();
    await context.Database.EnsureCreatedAsync();
    await CatalogSeedData.InitializeAsync(context);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapHealthChecks("/health");
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Catalog}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
