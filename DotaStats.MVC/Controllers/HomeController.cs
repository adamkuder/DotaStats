using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DotaStats.MVC.Models;

namespace DotaStats.MVC.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult About()
    {
        var model = new About
        {
            Title = "About DotaStats",
            Description = "DotaStats is a web application that provides statistics and insights about Dota 2 matches and players.",
            Tags = new List<string> { "Dota 2", "Statistics", "Gaming", "Web Application" }
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
