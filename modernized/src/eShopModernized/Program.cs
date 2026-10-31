using System.Data.Common;
using eShopModernized.Data;
using eShopModernized.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<DbConnection>(_ =>
{
    var connection = new SqliteConnection("Data Source=:memory:;Cache=Shared");
    connection.Open();
    return connection;
});
builder.Services.AddDbContext<CatalogContext>((serviceProvider, options) =>
    options.UseSqlite(serviceProvider.GetRequiredService<DbConnection>()));
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddSingleton<CatalogItemIdGenerator>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
    context.Database.EnsureCreated();
    await CatalogSeedData.InitializeAsync(context);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.MapHealthChecks("/health");
app.MapControllerRoute(
    name: "catalog-pic",
    pattern: "items/{catalogItemId:int}/pic",
    defaults: new { controller = "Catalog", action = "Picture" });
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Catalog}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
