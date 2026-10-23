using DotaStats.Application.Extentions;
using DotaStats.Infrastructure.Extensions;
using DotaStats.Infrastructure.Seeders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<DotaStats.MVC.Filters.DataRefreshFilter>();
builder.Services.AddControllersWithViews(options => options.Filters.AddService<DotaStats.MVC.Filters.DataRefreshFilter>());

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<DotaStatsSeeder>();
    await seeder.Seed();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
