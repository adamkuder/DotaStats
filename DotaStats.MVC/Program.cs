using DotaStats.Application.Extentions;
using DotaStats.Infrastructure.Extensions;
using DotaStats.Infrastructure.Persistence;
using DotaStats.Infrastructure.Seeders;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<DotaStats.MVC.Filters.DataRefreshFilter>();
builder.Services.AddControllersWithViews(options => options.Filters.AddService<DotaStats.MVC.Filters.DataRefreshFilter>());

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();

var app = builder.Build();

var seeder = app.Services.CreateScope().ServiceProvider.GetRequiredService<DotaStatsSeeder>();

await seeder.Seed();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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

