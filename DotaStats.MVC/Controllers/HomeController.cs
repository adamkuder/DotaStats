using System.Diagnostics;
using DotaStats.MVC.Models;
using Microsoft.AspNetCore.Mvc;

namespace DotaStats.MVC.Controllers;

public class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    public IActionResult About()
    {
        var model = new About
        {
            Title = "O DotaStats",
            Description = "DotaStats wyświetla statystyki Dota 2 z OpenDota. Przycisk odświeżania pobiera najnowsze dane."
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
