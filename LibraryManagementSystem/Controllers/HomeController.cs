
using System.Diagnostics;
using LP.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LP.Controllers
{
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

        // Handles unexpected server errors
        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            Response.StatusCode = StatusCodes.Status500InternalServerError;

            return View("Error500");
        }

        // Handles HTTP status codes: 401, 403, 404, 500, 503
        [AllowAnonymous]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult HandleStatusCode(int code)
        {
            int[] supportedCodes =
            {
                401,
                403,
                404,
                500,
                503
            };

            if (!supportedCodes.Contains(code))
            {
                code = StatusCodes.Status404NotFound;
            }

            Response.StatusCode = code;

            return code switch
            {
                401 => View("Error401"),
                403 => View("Error403"),
                404 => View("Error404"),
                500 => View("Error500"),
                503 => View("Error503"),
                _ => View("Error404")
            };
        }
    }
}
