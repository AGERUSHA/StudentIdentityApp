using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StudentIdentityApp.Models;

namespace StudentIdentityApp.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // Production-дағы қате беті (UseExceptionHandler осында жібереді).
    // Пайдаланушыға тек қысқа хабар мен RequestId көрсетіледі, Stack Trace — тек журналда.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (feature != null)
        {
            // RequestId арқылы пайдаланушы хабарлаған қатені журналдан табуға болады.
            _logger.LogError(feature.Error, "Өңделмеген қате. Жол: {Path}, RequestId: {RequestId}",
                feature.Path, requestId);
        }

        return View(new ErrorViewModel { RequestId = requestId });
    }
}
