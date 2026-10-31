using eShopModernized.Data;
using eShopModernized.Models;
using eShopModernized.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<CatalogContext>(options =>
    options.UseSqlite($"Data Source={Path.Combine(AppContext.BaseDirectory, "eshopmodernized.db")}"));
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddSingleton<CatalogItemIdGenerator>();
builder.Services.AddSingleton<eShopModernized.Infrastructure.BinaryObjectSerializer>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<CatalogContext>();
    context.Database.EnsureCreated();
    await CatalogSeedData.InitializeAsync(context);

    if (!await context.CatalogItems.AnyAsync(ci => ci.Id == 1))
    {
        if (!await context.CatalogBrands.AnyAsync(cb => cb.Id == 1))
        {
            context.CatalogBrands.Add(new CatalogBrand { Id = 1, Brand = "Contoso" });
        }

        if (!await context.CatalogTypes.AnyAsync(ct => ct.Id == 1))
        {
            context.CatalogTypes.Add(new CatalogType { Id = 1, Type = "Mug" });
        }

        context.CatalogItems.Add(new CatalogItem
        {
            Id = 1,
            Name = "Blue Mug",
            Description = "Blue branded mug",
            Price = 12.50m,
            PictureFileName = CatalogItem.DefaultPictureName,
            CatalogBrandId = 1,
            CatalogTypeId = 1,
            AvailableStock = 10,
            RestockThreshold = 2,
            MaxStockThreshold = 20,
            OnReorder = false
        });

        await context.SaveChangesAsync();
    }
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
