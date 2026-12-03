using EshopCatalog.Configuration;
using EshopCatalog.Data;
using EshopCatalog.Data.Seed;
using EshopCatalog.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var dataDirectory = DataDirectoryResolver.Resolve(builder.Configuration, builder.Environment);
Directory.CreateDirectory(dataDirectory);
Directory.CreateDirectory(Path.Combine(dataDirectory, "pictures"));

builder.Services.AddSingleton(new AppDataPaths(dataDirectory));
builder.Services.Configure<CatalogSeedOptions>(builder.Configuration.GetSection(CatalogSeedOptions.SectionName));
builder.Services.AddDbContext<CatalogDbContext>((serviceProvider, options) =>
{
    var paths = serviceProvider.GetRequiredService<AppDataPaths>();
    var connectionStringBuilder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(paths.DataDirectory, "catalog.db"),
        ForeignKeys = true,
        Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate,
        Cache = Microsoft.Data.Sqlite.SqliteCacheMode.Shared
    };
    options.UseSqlite(connectionStringBuilder.ToString());
});
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<CatalogIdGenerator>();
builder.Services.AddScoped<CatalogSeeder>();
builder.Services.AddControllersWithViews();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<CatalogSeeder>();
    await seeder.InitializeAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Catalog/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Catalog}/{action=Index}/{id?}");

app.Run();

public partial class Program
{
}
